using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.Common.Time;
using InventoryApplication.Application.DTOs.Sales;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Sales;
using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Sales;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryApplication.Application.Services.Sales;

public class SaleService : ISaleService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateSaleDto> _createValidator;
    private readonly ILogger<SaleService> _logger;

    public SaleService(
        AppDbContext context,
        IValidator<CreateSaleDto> createValidator,
        ILogger<SaleService> logger)
    {
        _context = context;
        _createValidator = createValidator;
        _logger = logger;
    }

    public async Task<SaleDto> CreateAsync(
        CreateSaleDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        await ValidateBuyerAsync(dto.CustomerId, dto.CompanyId, cancellationToken);

        var productIds = dto.Items
            .Select(i => i.ProductId)
            .Distinct()
            .ToList();

        var productsById = await _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var productId in productIds)
        {
            if (!productsById.TryGetValue(productId, out var product))
                throw new NotFoundException("محصول", productId);

            if (!product.IsActive)
                throw new BusinessRuleException($"محصول «{product.Name}» غیرفعال است و امکان فروش آن وجود ندارد.");
        }

        var saleNumber = await GenerateSaleNumberAsync(cancellationToken);
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var availableLots = await _context.StockLots
            .Include(l => l.PurchaseItem)
                .ThenInclude(pi => pi.Purchase)
            .Where(l => productIds.Contains(l.PurchaseItem.ProductId) && l.RemainingQuantity > 0)
            .OrderBy(l => l.PurchaseItem.Purchase.PurchaseDate)
            .ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);

        var lotsByProductId = availableLots
            .GroupBy(l => l.PurchaseItem.ProductId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var group in dto.Items.GroupBy(i => i.ProductId))
        {
            var product = productsById[group.Key];
            var totalRequested = group.Sum(i => Math.Round(i.Quantity, 3, MidpointRounding.AwayFromZero));
            var totalAvailable = lotsByProductId.TryGetValue(group.Key, out var productLots)
                ? productLots.Sum(l => l.RemainingQuantity)
                : 0m;

            if (totalAvailable <= 0m)
                throw new BusinessRuleException($"کالای «{product.Name}» در انبار موجودی ندارد.");

            if (totalRequested > totalAvailable)
            {
                throw new BusinessRuleException(
                    $"موجودی کالای «{product.Name}» کافی نیست؛ موجودی قابل فروش: {totalAvailable}، مقدار درخواستی: {totalRequested}.");
            }
        }

        // استخراج آخرین قیمت فروش پیشنهادی هر کالا از جدیدترین رکورد تاریخچه قیمت محموله‌های فعال (مستقل از UpdatedAt تغییر موجودی)
        var availableLotIds = availableLots.Select(l => l.Id).ToList();
        var latestHistorySalePriceByProductId = await _context.ProductPriceHistories
            .AsNoTracking()
            .Where(h => availableLotIds.Contains(h.StockLotId))
            .GroupBy(h => h.StockLot.PurchaseItem.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                LatestSalePrice = g
                    .OrderByDescending(h => h.ChangedAt)
                    .ThenByDescending(h => h.Id)
                    .Select(h => h.NewSalePrice)
                    .First()
            })
            .ToDictionaryAsync(x => x.ProductId, x => x.LatestSalePrice, cancellationToken);

        var latestSuggestedPriceByProductId = lotsByProductId.ToDictionary(
            kvp => kvp.Key,
            kvp => latestHistorySalePriceByProductId.TryGetValue(kvp.Key, out var historyPrice)
                ? historyPrice
                : kvp.Value
                    .OrderByDescending(l => l.CreatedAt)
                    .ThenByDescending(l => l.Id)
                    .First()
                    .SuggestedSalePrice);

        var sale = new Sale
        {
            SaleNumber = saleNumber,
            SaleDate = IranDateTimeHelper.ConvertToUtc(dto.SaleDate),
            CustomerId = dto.CustomerId,
            CompanyId = dto.CompanyId,
            Description = NormalizeOptional(dto.Description),
            CreatedAt = now
        };

        foreach (var itemDto in dto.Items)
        {
            var product = productsById[itemDto.ProductId];
            var quantity = Math.Round(itemDto.Quantity, 3, MidpointRounding.AwayFromZero);
            if (quantity <= 0m)
                throw new BusinessRuleException($"مقدار فروش کالای «{product.Name}» پس از گرد شدن باید بزرگ‌تر از صفر باشد.");

            var suggestedSalePrice = latestSuggestedPriceByProductId[itemDto.ProductId];

            var (discountPercent, discountAmount, actualSalePrice) = CalculateSalePricing(
                itemDto,
                suggestedSalePrice,
                product.Name);

            var saleItem = new SaleItem
            {
                ProductId = itemDto.ProductId,
                Quantity = quantity,
                SuggestedSalePrice = suggestedSalePrice,
                DiscountPercent = discountPercent,
                DiscountAmount = discountAmount,
                ActualSalePrice = actualSalePrice,
                Description = NormalizeOptional(itemDto.Description)
            };

            var productLots = lotsByProductId[itemDto.ProductId];
            var remainingToAllocate = quantity;

            foreach (var lot in productLots)
            {
                if (lot.RemainingQuantity <= 0m)
                    continue;

                var allocatedQty = Math.Min(lot.RemainingQuantity, remainingToAllocate);

                if (actualSalePrice < lot.PurchasePrice)
                {
                    throw new BusinessRuleException(
                        $"امکان فروش کالای «{product.Name}» با قیمت واحد {actualSalePrice:N0} زیر قیمت خرید محموله شماره {lot.Id} ({lot.PurchasePrice:N0}) وجود ندارد.");
                }

                lot.RemainingQuantity -= allocatedQty;
                lot.UpdatedAt = now;

                var allocation = new SaleItemAllocation
                {
                    StockLotId = lot.Id,
                    Quantity = allocatedQty,
                    UnitPurchasePrice = lot.PurchasePrice,
                    UnitSalePrice = actualSalePrice
                };

                saleItem.Allocations.Add(allocation);

                _context.StockMovements.Add(new StockMovement
                {
                    MovementType = StockMovementType.SaleOut,
                    Quantity = allocatedQty,
                    CreatedAt = now,
                    StockLotId = lot.Id,
                    SaleItemAllocation = allocation,
                    Description = $"خروج از انبار بابت فاکتور فروش شماره {saleNumber}"
                });

                remainingToAllocate -= allocatedQty;
                if (remainingToAllocate == 0m)
                    break;
            }

            if (remainingToAllocate > 0m)
                throw new BusinessRuleException($"موجودی کالای «{product.Name}» برای تکمیل تخصیص کافی نیست.");

            sale.SaleItems.Add(saleItem);
        }

        _context.Sales.Add(sale);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("شماره فاکتور فروش تکراری است؛ لطفاً مجدداً تلاش کنید.");
        }

        _logger.LogInformation(
            "فاکتور فروش {SaleNumber} (Id={SaleId}) با {ItemCount} ردیف ثبت و از انبار کسر شد.",
            sale.SaleNumber,
            sale.Id,
            sale.SaleItems.Count);

        return (await GetByIdAsync(sale.Id, cancellationToken))!;
    }

    public async Task<List<SaleDto>> GetAllAsync(
        int? customerId = null,
        int? companyId = null,
        int? productId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Sales.AsNoTracking();

        if (customerId.HasValue)
            query = query.Where(s => s.CustomerId == customerId.Value);

        if (companyId.HasValue)
            query = query.Where(s => s.CompanyId == companyId.Value);

        if (productId.HasValue)
            query = query.Where(s => s.SaleItems.Any(si => si.ProductId == productId.Value));

        IranDateTimeHelper.ValidateOptionalRange(fromDate, toDate);

        if (fromDate.HasValue)
        {
            var normalizedFrom = IranDateTimeHelper.GetFromUtc(fromDate.Value);
            query = query.Where(s => s.SaleDate >= normalizedFrom);
        }

        if (toDate.HasValue)
        {
            var (endUtc, isExclusive) = IranDateTimeHelper.GetToUtcBound(toDate.Value);
            query = isExclusive
                ? query.Where(s => s.SaleDate < endUtc)
                : query.Where(s => s.SaleDate <= endUtc);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.SaleNumber, pattern, LikeHelper.EscapeCharacter) ||
                (s.Customer != null && EF.Functions.ILike(s.Customer.Name, pattern, LikeHelper.EscapeCharacter)) ||
                (s.Company != null && EF.Functions.ILike(s.Company.Name, pattern, LikeHelper.EscapeCharacter)));
        }

        var sales = await ProjectToSaleDto(
                query
                    .OrderByDescending(s => s.SaleDate)
                    .ThenByDescending(s => s.Id))
            .ToListAsync(cancellationToken);

        foreach (var sale in sales)
            PopulateCalculatedTotals(sale);

        return sales;
    }

    public async Task<SaleDto?> GetByIdAsync(
        int saleId,
        CancellationToken cancellationToken = default)
    {
        var sale = await ProjectToSaleDto(
                _context.Sales
                    .AsNoTracking()
                    .Where(s => s.Id == saleId))
            .FirstOrDefaultAsync(cancellationToken);

        if (sale is not null)
            PopulateCalculatedTotals(sale);

        return sale;
    }

    private static (decimal DiscountPercent, decimal DiscountAmount, decimal ActualSalePrice) CalculateSalePricing(
        CreateSaleItemDto itemDto,
        decimal suggestedSalePrice,
        string productName)
    {
        // حالت ۱: فروشنده قیمت فروش واقعی نهایی را وارد کرده است -> محاسبه خودکار مبلغ و درصد تخفیف از آخرین قیمت پیشنهادی
        if (itemDto.ActualSalePrice.HasValue)
        {
            var actualSalePrice = Math.Round(itemDto.ActualSalePrice.Value, 2, MidpointRounding.AwayFromZero);

            if (actualSalePrice < suggestedSalePrice)
            {
                var discountAmount = suggestedSalePrice - actualSalePrice;
                var discountPercent = suggestedSalePrice > 0m
                    ? Math.Clamp(
                        Math.Round(discountAmount / suggestedSalePrice * 100m, 2, MidpointRounding.AwayFromZero),
                        0m,
                        100m)
                    : 0m;

                return (discountPercent, discountAmount, actualSalePrice);
            }

            return (0m, 0m, actualSalePrice);
        }

        // حالت ۲: فروشنده درصد تخفیف وارد کرده است
        if ((itemDto.DiscountPercent ?? 0m) > 0m)
        {
            var discountPercent = Math.Round(itemDto.DiscountPercent!.Value, 2, MidpointRounding.AwayFromZero);
            var discountAmount = Math.Min(
                Math.Round(suggestedSalePrice * discountPercent / 100m, 2, MidpointRounding.AwayFromZero),
                suggestedSalePrice);

            var actualSalePrice = suggestedSalePrice - discountAmount;
            return (discountPercent, discountAmount, actualSalePrice);
        }

        // حالت ۳: فروشنده مبلغ تخفیف واحد وارد کرده است
        if ((itemDto.DiscountAmount ?? 0m) > 0m)
        {
            var discountAmount = Math.Round(itemDto.DiscountAmount!.Value, 2, MidpointRounding.AwayFromZero);
            if (discountAmount > suggestedSalePrice)
            {
                throw new BusinessRuleException(
                    $"مبلغ تخفیف کالای «{productName}» ({discountAmount:N0}) نمی‌تواند بیشتر از قیمت پیشنهادی فروش ({suggestedSalePrice:N0}) باشد.");
            }

            var discountPercent = suggestedSalePrice > 0m
                ? Math.Clamp(
                    Math.Round(discountAmount / suggestedSalePrice * 100m, 2, MidpointRounding.AwayFromZero),
                    0m,
                    100m)
                : 0m;

            var actualSalePrice = suggestedSalePrice - discountAmount;
            return (discountPercent, discountAmount, actualSalePrice);
        }

        // حالت ۴: بدون تخفیف و بدون قیمت سفارشی -> فروش با آخرین قیمت پیشنهادی سیستم
        return (0m, 0m, suggestedSalePrice);
    }

    private async Task ValidateBuyerAsync(
        int? customerId,
        int? companyId,
        CancellationToken cancellationToken)
    {
        if (companyId.HasValue)
        {
            var company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == companyId.Value, cancellationToken);

            if (company is null)
                throw new NotFoundException("شرکت", companyId.Value);

            if (!company.IsActive)
                throw new BusinessRuleException($"شرکت «{company.Name}» غیرفعال است و امکان ثبت فاکتور فروش برای آن وجود ندارد.");
        }

        if (customerId.HasValue)
        {
            var customer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == customerId.Value, cancellationToken);

            if (customer is null)
                throw new NotFoundException("مشتری", customerId.Value);

            if (!customer.IsActive)
                throw new BusinessRuleException($"مشتری «{customer.Name}» غیرفعال است و امکان ثبت فاکتور فروش برای آن وجود ندارد.");

            if (companyId.HasValue &&
                customer.CompanyId.HasValue &&
                customer.CompanyId.Value != companyId.Value)
            {
                throw new BusinessRuleException(
                    $"مشتری «{customer.Name}» متعلق به شرکت دیگری است و نمی‌تواند به عنوان نماینده این شرکت در فاکتور ثبت شود.");
            }
        }
    }

    private static IQueryable<SaleDto> ProjectToSaleDto(IQueryable<Sale> query)
    {
        return query.Select(s => new SaleDto
        {
            Id = s.Id,
            SaleNumber = s.SaleNumber,
            SaleDate = s.SaleDate,
            CustomerId = s.CustomerId,
            CustomerName = s.Customer != null ? s.Customer.Name : null,
            CompanyId = s.CompanyId,
            CompanyName = s.Company != null ? s.Company.Name : null,
            Description = s.Description,
            CreatedAt = s.CreatedAt,
            Items = s.SaleItems
                .OrderBy(si => si.Id)
                .Select(si => new SaleItemDto
                {
                    Id = si.Id,
                    ProductId = si.ProductId,
                    ProductName = si.Product.Name,
                    ProductSku = si.Product.Sku,
                    Unit = si.Product.Unit,
                    Quantity = si.Quantity,
                    SuggestedSalePrice = si.SuggestedSalePrice,
                    DiscountPercent = si.DiscountPercent,
                    DiscountAmount = si.DiscountAmount,
                    ActualSalePrice = si.ActualSalePrice,
                    Description = si.Description,
                    Allocations = si.Allocations
                        .OrderBy(a => a.Id)
                        .Select(a => new SaleItemAllocationDto
                        {
                            Id = a.Id,
                            StockLotId = a.StockLotId,
                            PurchaseId = a.StockLot.PurchaseItem.PurchaseId,
                            PurchaseNumber = a.StockLot.PurchaseItem.Purchase.PurchaseNumber,
                            Quantity = a.Quantity,
                            ReturnedQuantity = a.SaleReturnItems.Sum(ri => ri.Quantity),
                            UnitPurchasePrice = a.UnitPurchasePrice,
                            UnitSalePrice = a.UnitSalePrice
                        })
                        .ToList()
                })
                .ToList()
        });
    }

    private static void PopulateCalculatedTotals(SaleDto sale)
    {
        decimal totalSuggested = 0m;
        decimal totalDiscount = 0m;
        decimal totalNet = 0m;
        decimal totalCost = 0m;

        foreach (var item in sale.Items)
        {
            var lineSuggested = Math.Round(item.Quantity * item.SuggestedSalePrice, 2, MidpointRounding.AwayFromZero);
            var lineDiscount = Math.Round(item.Quantity * item.DiscountAmount, 2, MidpointRounding.AwayFromZero);
            var lineNet = Math.Round(item.Quantity * item.ActualSalePrice, 2, MidpointRounding.AwayFromZero);

            decimal lineCost = 0m;
            decimal lineReturned = 0m;
            foreach (var allocation in item.Allocations)
            {
                allocation.LineCostTotal = Math.Round(allocation.Quantity * allocation.UnitPurchasePrice, 2, MidpointRounding.AwayFromZero);
                allocation.LineRevenueTotal = Math.Round(allocation.Quantity * allocation.UnitSalePrice, 2, MidpointRounding.AwayFromZero);
                allocation.LineProfit = allocation.LineRevenueTotal - allocation.LineCostTotal;
                lineCost += allocation.LineCostTotal;
                lineReturned += allocation.ReturnedQuantity;
            }

            item.ReturnedQuantity = lineReturned;
            item.LineSuggestedTotal = lineSuggested;
            item.LineDiscountTotal = lineDiscount;
            item.LineNetTotal = lineNet;
            item.LineCostTotal = lineCost;
            item.LineProfit = lineNet - lineCost;

            totalSuggested += lineSuggested;
            totalDiscount += lineDiscount;
            totalNet += lineNet;
            totalCost += lineCost;
        }

        sale.TotalSuggestedAmount = totalSuggested;
        sale.TotalDiscountAmount = totalDiscount;
        sale.TotalNetAmount = totalNet;
        sale.TotalCostAmount = totalCost;
        sale.TotalProfit = totalNet - totalCost;
    }

    private async Task<string> GenerateSaleNumberAsync(CancellationToken cancellationToken)
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");

        while (true)
        {
            var randomPart = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var candidate = $"SAL-{datePart}-{randomPart}";

            var exists = await _context.Sales
                .AnyAsync(s => s.SaleNumber == candidate, cancellationToken);

            if (!exists)
                return candidate;
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
