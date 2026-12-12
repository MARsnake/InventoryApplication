using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.Common.Time;
using InventoryApplication.Application.DTOs.Purchases;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Purchases;
using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Domain.Entities.Purchases;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryApplication.Application.Services.Purchases;

public class PurchaseService : IPurchaseService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreatePurchaseDto> _createValidator;
    private readonly IValidator<UpdatePurchaseDto> _updateValidator;
    private readonly ILogger<PurchaseService> _logger;

    public PurchaseService(
        AppDbContext context,
        IValidator<CreatePurchaseDto> createValidator,
        IValidator<UpdatePurchaseDto> updateValidator,
        ILogger<PurchaseService> logger)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<PurchaseDto> CreateAsync(
        CreatePurchaseDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        await EnsureSupplierIsActiveAsync(dto.SupplierId, cancellationToken);

        var purchaseItems = await BuildPurchaseItemsAsync(dto.Items, cancellationToken);
        var purchaseNumber = await GeneratePurchaseNumberAsync(cancellationToken);

        var purchase = new Purchase
        {
            PurchaseNumber = purchaseNumber,
            PurchaseDate = IranDateTimeHelper.ConvertToUtc(dto.PurchaseDate),
            Status = PurchaseStatus.Pending,
            SupplierId = dto.SupplierId,
            Description = NormalizeDescription(dto.Description),
            CreatedAt = DateTime.UtcNow,
            PurchaseItems = purchaseItems
        };

        _context.Purchases.Add(purchase);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("شماره سند خرید تکراری است؛ لطفاً مجدداً تلاش کنید.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("تأمین‌کننده یا یکی از کالاهای انتخاب‌شده معتبر نیست.");
        }

        return (await GetByIdAsync(purchase.Id, cancellationToken))!;
    }

    public async Task<List<PurchaseDto>> GetAllAsync(
        int? supplierId = null,
        PurchaseStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Purchases.AsNoTracking();

        if (supplierId.HasValue)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        IranDateTimeHelper.ValidateOptionalRange(fromDate, toDate);

        if (fromDate.HasValue)
        {
            var normalizedFrom = IranDateTimeHelper.GetFromUtc(fromDate.Value);
            query = query.Where(p => p.PurchaseDate >= normalizedFrom);
        }

        if (toDate.HasValue)
        {
            var (endUtc, isExclusive) = IranDateTimeHelper.GetToUtcBound(toDate.Value);
            query = isExclusive
                ? query.Where(p => p.PurchaseDate < endUtc)
                : query.Where(p => p.PurchaseDate <= endUtc);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.PurchaseNumber, pattern, LikeHelper.EscapeCharacter) ||
                EF.Functions.ILike(p.Supplier.Name, pattern, LikeHelper.EscapeCharacter));
        }

        var purchases = await ProjectToPurchaseDto(
                query
                    .OrderByDescending(p => p.PurchaseDate)
                    .ThenByDescending(p => p.Id))
            .ToListAsync(cancellationToken);

        foreach (var purchase in purchases)
            PopulateCalculatedTotals(purchase);

        return purchases;
    }

    public async Task<PurchaseDto?> GetByIdAsync(
        int purchaseId,
        CancellationToken cancellationToken = default)
    {
        var purchase = await ProjectToPurchaseDto(
                _context.Purchases
                    .AsNoTracking()
                    .Where(p => p.Id == purchaseId))
            .FirstOrDefaultAsync(cancellationToken);

        if (purchase is not null)
            PopulateCalculatedTotals(purchase);

        return purchase;
    }

    public async Task<PurchaseDto> UpdateAsync(
        UpdatePurchaseDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var purchase = await _context.Purchases
            .Include(p => p.PurchaseItems)
            .FirstOrDefaultAsync(p => p.Id == dto.Id, cancellationToken);

        if (purchase is null)
            throw new NotFoundException("سند خرید", dto.Id);

        if (purchase.Status != PurchaseStatus.Pending)
            throw new BusinessRuleException("فقط اسناد خرید در وضعیت در انتظار تأیید (Pending) قابل ویرایش هستند.");

        await EnsureSupplierIsActiveAsync(dto.SupplierId, cancellationToken);

        var newItems = await BuildPurchaseItemsAsync(dto.Items, cancellationToken);

        _context.PurchaseItems.RemoveRange(purchase.PurchaseItems);

        purchase.SupplierId = dto.SupplierId;
        purchase.PurchaseDate = IranDateTimeHelper.ConvertToUtc(dto.PurchaseDate);
        purchase.Description = NormalizeDescription(dto.Description);
        purchase.UpdatedAt = DateTime.UtcNow;
        purchase.PurchaseItems = newItems;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وابستگی‌های ثبت‌شده، امکان ویرایش ردیف‌های این سند خرید وجود ندارد.");
        }

        return (await GetByIdAsync(purchase.Id, cancellationToken))!;
    }

    public async Task<PurchaseDto> ApproveAsync(
        int purchaseId,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _context.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.PurchaseItems)
                .ThenInclude(pi => pi.Product)
            .Include(p => p.PurchaseItems)
                .ThenInclude(pi => pi.StockLot)
            .FirstOrDefaultAsync(p => p.Id == purchaseId, cancellationToken);

        if (purchase is null)
            throw new NotFoundException("سند خرید", purchaseId);

        if (purchase.Status == PurchaseStatus.Approved)
            throw new BusinessRuleException("این سند خرید قبلاً تأیید شده و کالاهای آن وارد انبار شده‌اند.");

        if (purchase.Status == PurchaseStatus.Rejected)
            throw new BusinessRuleException("این سند خرید قبلاً رد شده است و امکان تأیید آن وجود ندارد.");

        if (purchase.PurchaseItems.Count == 0)
            throw new BusinessRuleException("سند خرید بدون ردیف کالا قابل تأیید نیست.");

        if (!purchase.Supplier.IsActive)
            throw new BusinessRuleException($"تأمین‌کننده «{purchase.Supplier.Name}» غیرفعال است و امکان تأیید سند خرید آن وجود ندارد.");

        foreach (var item in purchase.PurchaseItems)
        {
            if (!item.Product.IsActive)
                throw new BusinessRuleException($"محصول «{item.Product.Name}» غیرفعال است و امکان ورود آن به انبار وجود ندارد.");

            if (item.StockLot is not null)
                throw new BusinessRuleException($"برای ردیف کالای «{item.Product.Name}» قبلاً محموله انبار ثبت شده است.");
        }

        var now = DateTime.UtcNow;

        // تعیین قیمت فروش پیشنهادی واحد و جدیدترین برای هر کالا در این سند خرید
        var unifiedSalePriceByProductId = purchase.PurchaseItems
            .GroupBy(pi => pi.ProductId)
            .ToDictionary(
                g => g.Key,
                g => g.Where(i => !i.IsGift).OrderBy(i => i.Id).LastOrDefault()?.SuggestedSalePrice
                    ?? g.OrderBy(i => i.Id).Last().SuggestedSalePrice);

        var approvedProductIds = unifiedSalePriceByProductId.Keys.ToList();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // همگام‌سازی قیمت فروش پیشنهادی تمام محموله‌های فعال قبلی این کالاها با آخرین قیمت فروش جدید (با حفظ کامل تاریخچه هر محموله)
            var existingActiveLots = await _context.StockLots
                .Include(l => l.PurchaseItem)
                .Where(l => approvedProductIds.Contains(l.PurchaseItem.ProductId) && l.RemainingQuantity > 0)
                .ToListAsync(cancellationToken);

            var existingActiveLotIds = existingActiveLots.Select(l => l.Id).ToList();
            Dictionary<int, decimal?> latestPurchasePriceByExistingLotId = [];

            if (existingActiveLotIds.Count > 0)
            {
                latestPurchasePriceByExistingLotId = await _context.StockLots
                    .AsNoTracking()
                    .Where(l => existingActiveLotIds.Contains(l.Id))
                    .Select(l => new
                    {
                        l.Id,
                        LatestPurchasePrice = l.PriceHistories
                            .OrderByDescending(h => h.ChangedAt)
                            .ThenByDescending(h => h.Id)
                            .Select(h => (decimal?)h.NewPurchasePrice)
                            .FirstOrDefault()
                    })
                    .ToDictionaryAsync(x => x.Id, x => x.LatestPurchasePrice, cancellationToken);
            }

            purchase.Status = PurchaseStatus.Approved;
            purchase.UpdatedAt = now;

            foreach (var item in purchase.PurchaseItems)
            {
                var unifiedSalePrice = unifiedSalePriceByProductId[item.ProductId];

                var stockLot = new StockLot
                {
                    PurchaseItemId = item.Id,
                    InitialQuantity = item.Quantity,
                    RemainingQuantity = item.Quantity,
                    PurchasePrice = item.PurchasePrice,
                    SuggestedSalePrice = unifiedSalePrice,
                    CreatedAt = now
                };

                var initialPriceHistory = new ProductPriceHistory
                {
                    StockLot = stockLot,
                    OldPurchasePrice = null,
                    NewPurchasePrice = item.PurchasePrice,
                    OldSalePrice = null,
                    NewSalePrice = unifiedSalePrice,
                    ChangedAt = now,
                    Description = item.IsGift
                        ? $"ثبت قیمت اولیه محموله اشانتیون (سند خرید {purchase.PurchaseNumber})"
                        : $"ثبت قیمت اولیه محموله ورودی (سند خرید {purchase.PurchaseNumber})"
                };

                var stockMovement = new StockMovement
                {
                    MovementType = StockMovementType.PurchaseIn,
                    Quantity = item.Quantity,
                    CreatedAt = now,
                    StockLot = stockLot,
                    PurchaseItemId = item.Id,
                    Description = $"ورود به انبار بابت تأیید سند خرید شماره {purchase.PurchaseNumber}"
                };

                _context.StockLots.Add(stockLot);
                _context.ProductPriceHistories.Add(initialPriceHistory);
                _context.StockMovements.Add(stockMovement);
            }

            foreach (var existingLot in existingActiveLots)
            {
                var newSalePrice = unifiedSalePriceByProductId[existingLot.PurchaseItem.ProductId];
                if (existingLot.SuggestedSalePrice == newSalePrice)
                    continue;

                var oldSalePrice = existingLot.SuggestedSalePrice;
                var refPurchasePrice = latestPurchasePriceByExistingLotId.TryGetValue(existingLot.Id, out var latestPrice) && latestPrice.HasValue
                    ? latestPrice.Value
                    : existingLot.PurchasePrice;

                // قیمت خرید اولیه محموله قبلی قفل می‌ماند و فقط قیمت فروش پیشنهادی با تاریخچه همگام می‌شود
                existingLot.SuggestedSalePrice = newSalePrice;
                existingLot.UpdatedAt = now;

                _context.ProductPriceHistories.Add(new ProductPriceHistory
                {
                    StockLotId = existingLot.Id,
                    OldPurchasePrice = refPurchasePrice,
                    NewPurchasePrice = refPurchasePrice,
                    OldSalePrice = oldSalePrice,
                    NewSalePrice = newSalePrice,
                    ChangedAt = now,
                    Description = $"همگام‌سازی قیمت فروش محموله با آخرین قیمت خرید تأییدشده ({purchase.PurchaseNumber})"
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "سند خرید {PurchaseNumber} (Id={PurchaseId}) با {ItemCount} ردیف تأیید و وارد انبار شد.",
                purchase.PurchaseNumber,
                purchase.Id,
                purchase.PurchaseItems.Count);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("این سند خرید قبلاً تأیید و وارد انبار شده است.");
        }

        return (await GetByIdAsync(purchase.Id, cancellationToken))!;
    }

    public async Task<PurchaseDto> RejectAsync(
        int purchaseId,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _context.Purchases
            .FirstOrDefaultAsync(p => p.Id == purchaseId, cancellationToken);

        if (purchase is null)
            throw new NotFoundException("سند خرید", purchaseId);

        if (purchase.Status == PurchaseStatus.Approved)
            throw new BusinessRuleException("سند خرید تأییدشده وارد انبار شده است و قابل رد کردن نیست.");

        if (purchase.Status == PurchaseStatus.Rejected)
            throw new BusinessRuleException("این سند خرید قبلاً رد شده است.");

        purchase.Status = PurchaseStatus.Rejected;
        purchase.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(purchase.Id, cancellationToken))!;
    }

    public async Task DeleteAsync(
        int purchaseId,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _context.Purchases
            .Include(p => p.PurchaseItems)
            .FirstOrDefaultAsync(p => p.Id == purchaseId, cancellationToken);

        if (purchase is null)
            throw new NotFoundException("سند خرید", purchaseId);

        if (purchase.Status != PurchaseStatus.Pending)
            throw new BusinessRuleException("فقط اسناد خرید تأییدنشده (Pending) قابل حذف فیزیکی هستند.");

        _context.PurchaseItems.RemoveRange(purchase.PurchaseItems);
        _context.Purchases.Remove(purchase);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود سوابق انبار وابسته، امکان حذف این سند خرید وجود ندارد.");
        }
    }

    private async Task EnsureSupplierIsActiveAsync(int supplierId, CancellationToken cancellationToken)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken);

        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", supplierId);

        if (!supplier.IsActive)
            throw new BusinessRuleException($"تأمین‌کننده «{supplier.Name}» غیرفعال است و امکان ثبت خرید برای آن وجود ندارد.");
    }

    private async Task<List<PurchaseItem>> BuildPurchaseItemsAsync(
        List<CreatePurchaseItemDto> itemDtos,
        CancellationToken cancellationToken)
    {
        var productIds = itemDtos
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
                throw new BusinessRuleException($"محصول «{product.Name}» غیرفعال است و امکان ثبت خرید برای آن وجود ندارد.");
        }

        // بیشترین قیمت فروش پیشنهادی در ردیف‌های عادی همین فاکتور (برای قیمت‌گذاری خودکار اشانتیون کالاهای جدید)
        var invoiceMaxSalePriceByProduct = itemDtos
            .Where(i => !i.IsGift && i.SuggestedSalePrice.HasValue)
            .GroupBy(i => i.ProductId)
            .ToDictionary(
                g => g.Key,
                g => Math.Round(g.Max(x => x.SuggestedSalePrice!.Value), 2, MidpointRounding.AwayFromZero));

        // بارگذاری یک‌جای بیشترین قیمت فروش محموله‌های قبلی برای اشانتیون‌هایی که قیمت فروششان خالی است
        var giftProductIdsNeedingFallback = itemDtos
            .Where(i => i.IsGift && !i.SuggestedSalePrice.HasValue)
            .Select(i => i.ProductId)
            .Distinct()
            .ToList();

        Dictionary<int, decimal> dbMaxSalePriceByProduct = [];
        if (giftProductIdsNeedingFallback.Count > 0)
        {
            dbMaxSalePriceByProduct = await _context.StockLots
                .AsNoTracking()
                .Where(l => giftProductIdsNeedingFallback.Contains(l.PurchaseItem.ProductId))
                .GroupBy(l => l.PurchaseItem.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    MaxSuggestedSalePrice = g.Max(l => l.SuggestedSalePrice)
                })
                .ToDictionaryAsync(x => x.ProductId, x => x.MaxSuggestedSalePrice, cancellationToken);
        }

        var result = new List<PurchaseItem>(itemDtos.Count);

        foreach (var itemDto in itemDtos)
        {
            var product = productsById[itemDto.ProductId];
            var quantity = Math.Round(itemDto.Quantity, 3, MidpointRounding.AwayFromZero);

            if (quantity <= 0m)
                throw new BusinessRuleException($"مقدار کالای «{product.Name}» پس از گرد شدن باید بزرگ‌تر از صفر باشد.");

            if (itemDto.IsGift)
            {
                decimal suggestedSalePrice;
                if (itemDto.SuggestedSalePrice.HasValue)
                {
                    suggestedSalePrice = Math.Round(itemDto.SuggestedSalePrice.Value, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    var hasDbMax = dbMaxSalePriceByProduct.TryGetValue(itemDto.ProductId, out var dbMax);
                    var hasInvoiceMax = invoiceMaxSalePriceByProduct.TryGetValue(itemDto.ProductId, out var invoiceMax);

                    if (!hasDbMax && !hasInvoiceMax)
                    {
                        throw new BusinessRuleException(
                            $"برای کالای اشانتیون «{product.Name}» هیچ سابقه قیمت فروشی در انبار یا در همین سند خرید وجود ندارد؛ لطفاً قیمت پیشنهادی فروش را وارد کنید.");
                    }

                    suggestedSalePrice = hasDbMax && hasInvoiceMax
                        ? Math.Max(dbMax, invoiceMax)
                        : hasDbMax ? dbMax : invoiceMax;
                }

                result.Add(new PurchaseItem
                {
                    ProductId = itemDto.ProductId,
                    Quantity = quantity,
                    UnitBasePrice = 0m,
                    DiscountPercent = 0m,
                    DiscountAmount = 0m,
                    PurchasePrice = 0m,
                    SuggestedSalePrice = suggestedSalePrice,
                    IsGift = true,
                    Description = NormalizeDescription(itemDto.Description)
                });

                continue;
            }

            var unitBasePrice = Math.Round(itemDto.UnitBasePrice, 2, MidpointRounding.AwayFromZero);
            if (unitBasePrice <= 0m)
                throw new BusinessRuleException($"قیمت پایه واحد برای کالای «{product.Name}» باید بزرگ‌تر از صفر باشد.");

            decimal discountPercent = 0m;
            decimal discountAmount = 0m;

            if ((itemDto.DiscountPercent ?? 0m) > 0m)
            {
                discountPercent = Math.Round(itemDto.DiscountPercent!.Value, 2, MidpointRounding.AwayFromZero);
                discountAmount = Math.Min(
                    Math.Round(unitBasePrice * discountPercent / 100m, 2, MidpointRounding.AwayFromZero),
                    unitBasePrice);
            }
            else if ((itemDto.DiscountAmount ?? 0m) > 0m)
            {
                discountAmount = Math.Round(itemDto.DiscountAmount!.Value, 2, MidpointRounding.AwayFromZero);
                if (discountAmount > unitBasePrice)
                    throw new BusinessRuleException($"مبلغ تخفیف کالای «{product.Name}» نمی‌تواند بیشتر از قیمت پایه واحد باشد.");

                discountPercent = Math.Clamp(
                    Math.Round(discountAmount / unitBasePrice * 100m, 2, MidpointRounding.AwayFromZero),
                    0m,
                    100m);
            }

            var purchasePrice = unitBasePrice - discountAmount;
            var regularSuggestedSalePrice = Math.Round(itemDto.SuggestedSalePrice!.Value, 2, MidpointRounding.AwayFromZero);

            result.Add(new PurchaseItem
            {
                ProductId = itemDto.ProductId,
                Quantity = quantity,
                UnitBasePrice = unitBasePrice,
                DiscountPercent = discountPercent,
                DiscountAmount = discountAmount,
                PurchasePrice = purchasePrice,
                SuggestedSalePrice = regularSuggestedSalePrice,
                IsGift = false,
                Description = NormalizeDescription(itemDto.Description)
            });
        }

        return result;
    }

    private static IQueryable<PurchaseDto> ProjectToPurchaseDto(IQueryable<Purchase> query)
    {
        return query.Select(p => new PurchaseDto
        {
            Id = p.Id,
            PurchaseNumber = p.PurchaseNumber,
            PurchaseDate = p.PurchaseDate,
            Status = p.Status,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier.Name,
            Description = p.Description,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.PurchaseItems
                .OrderBy(pi => pi.Id)
                .Select(pi => new PurchaseItemDto
                {
                    Id = pi.Id,
                    ProductId = pi.ProductId,
                    ProductName = pi.Product.Name,
                    ProductSku = pi.Product.Sku,
                    Unit = pi.Product.Unit,
                    Quantity = pi.Quantity,
                    UnitBasePrice = pi.UnitBasePrice,
                    DiscountPercent = pi.DiscountPercent,
                    DiscountAmount = pi.DiscountAmount,
                    PurchasePrice = pi.PurchasePrice,
                    SuggestedSalePrice = pi.SuggestedSalePrice,
                    IsGift = pi.IsGift,
                    StockLotId = pi.StockLot != null ? pi.StockLot.Id : null,
                    Description = pi.Description
                })
                .ToList()
        });
    }

    private static void PopulateCalculatedTotals(PurchaseDto purchase)
    {
        decimal totalBase = 0m;
        decimal totalDiscount = 0m;
        decimal totalNet = 0m;

        foreach (var item in purchase.Items)
        {
            var lineBase = Math.Round(item.Quantity * item.UnitBasePrice, 2, MidpointRounding.AwayFromZero);
            var lineDiscount = Math.Round(item.Quantity * item.DiscountAmount, 2, MidpointRounding.AwayFromZero);
            var lineNet = Math.Round(item.Quantity * item.PurchasePrice, 2, MidpointRounding.AwayFromZero);

            item.LineTotal = lineNet;
            totalBase += lineBase;
            totalDiscount += lineDiscount;
            totalNet += lineNet;
        }

        purchase.TotalBaseAmount = totalBase;
        purchase.TotalDiscountAmount = totalDiscount;
        purchase.TotalNetAmount = totalNet;
    }

    private async Task<string> GeneratePurchaseNumberAsync(CancellationToken cancellationToken)
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");

        while (true)
        {
            var randomPart = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var candidate = $"PUR-{datePart}-{randomPart}";

            var exists = await _context.Purchases
                .AnyAsync(p => p.PurchaseNumber == candidate, cancellationToken);

            if (!exists)
                return candidate;
        }
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
