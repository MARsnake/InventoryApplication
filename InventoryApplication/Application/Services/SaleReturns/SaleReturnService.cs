using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.SaleReturns;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.SaleReturns;
using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Sales;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryApplication.Application.Services.SaleReturns;

public class SaleReturnService : ISaleReturnService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateSaleReturnDto> _createValidator;
    private readonly ILogger<SaleReturnService> _logger;

    public SaleReturnService(
        AppDbContext context,
        IValidator<CreateSaleReturnDto> createValidator,
        ILogger<SaleReturnService> logger)
    {
        _context = context;
        _createValidator = createValidator;
        _logger = logger;
    }

    public async Task<SaleReturnDto> CreateAsync(
        CreateSaleReturnDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var returnNumber = await GenerateReturnNumberAsync(cancellationToken);
        var returnDate = NormalizeToUtc(dto.ReturnDate);
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var sale = await _context.Sales
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Allocations)
                    .ThenInclude(a => a.StockLot)
                        .ThenInclude(l => l.PurchaseItem)
                            .ThenInclude(pi => pi.Purchase)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Allocations)
                    .ThenInclude(a => a.SaleReturnItems)
            .FirstOrDefaultAsync(s => s.Id == dto.SaleId, cancellationToken);

        if (sale is null)
            throw new NotFoundException("فاکتور فروش", dto.SaleId);

        if (returnDate < sale.SaleDate)
        {
            throw new BusinessRuleException(
                "تاریخ ثبت مرجوعی نمی‌تواند قبل از تاریخ ثبت فاکتور فروش باشد.");
        }

        var saleItemsById = sale.SaleItems.ToDictionary(si => si.Id);

        var alreadyReturnedByAllocationId = sale.SaleItems
            .SelectMany(si => si.Allocations)
            .ToDictionary(
                a => a.Id,
                a => a.SaleReturnItems.Sum(ri => ri.Quantity));

        var saleReturn = new SaleReturn
        {
            ReturnNumber = returnNumber,
            ReturnDate = returnDate,
            SaleId = sale.Id,
            Description = dto.Description.Trim(),
            CreatedAt = now
        };

        foreach (var itemDto in dto.Items)
        {
            if (!saleItemsById.TryGetValue(itemDto.SaleItemId, out var saleItem))
            {
                throw new BusinessRuleException(
                    $"ردیف فروش با شناسه {itemDto.SaleItemId} متعلق به فاکتور فروش شماره {sale.SaleNumber} نیست.");
            }

            var requestedReturnQty = Math.Round(itemDto.Quantity, 3, MidpointRounding.AwayFromZero);
            if (requestedReturnQty <= 0m)
            {
                throw new BusinessRuleException(
                    $"مقدار مرجوعی کالای «{saleItem.Product.Name}» پس از گرد شدن باید بزرگ‌تر از صفر باشد.");
            }

            var alreadyReturnedForItem = saleItem.Allocations
                .Sum(a => alreadyReturnedByAllocationId[a.Id]);

            var maxReturnableForItem = saleItem.Quantity - alreadyReturnedForItem;
            if (requestedReturnQty > maxReturnableForItem)
            {
                throw new BusinessRuleException(
                    $"مقدار مرجوعی کالای «{saleItem.Product.Name}» ({requestedReturnQty}) بیشتر از مقدار قابل مرجوع باقی‌مانده این ردیف ({maxReturnableForItem}) است.");
            }

            // برگشت معکوس FIFO: ابتدا به جدیدترین محموله مصرف‌شده در این ردیف فروش برمی‌گردد
            var reverseFifoAllocations = saleItem.Allocations
                .OrderByDescending(a => a.StockLot.PurchaseItem.Purchase.PurchaseDate)
                .ThenByDescending(a => a.StockLotId)
                .ThenByDescending(a => a.Id)
                .ToList();

            var remainingToReturn = requestedReturnQty;
            var itemDescription = NormalizeOptional(itemDto.Description);

            foreach (var allocation in reverseFifoAllocations)
            {
                var allocationReturnable = allocation.Quantity - alreadyReturnedByAllocationId[allocation.Id];
                if (allocationReturnable <= 0m)
                    continue;

                var returnQty = Math.Min(allocationReturnable, remainingToReturn);

                alreadyReturnedByAllocationId[allocation.Id] += returnQty;

                allocation.StockLot.RemainingQuantity += returnQty;
                allocation.StockLot.UpdatedAt = now;

                var returnItem = new SaleReturnItem
                {
                    SaleItemAllocationId = allocation.Id,
                    Quantity = returnQty,
                    Description = itemDescription
                };

                saleReturn.SaleReturnItems.Add(returnItem);

                _context.StockMovements.Add(new StockMovement
                {
                    MovementType = StockMovementType.ReturnIn,
                    Quantity = returnQty,
                    CreatedAt = now,
                    StockLotId = allocation.StockLotId,
                    SaleReturnItem = returnItem,
                    Description = $"برگشت به انبار بابت سند مرجوعی شماره {returnNumber} (فاکتور {sale.SaleNumber})"
                });

                remainingToReturn -= returnQty;
                if (remainingToReturn == 0m)
                    break;
            }

            if (remainingToReturn > 0m)
            {
                throw new BusinessRuleException(
                    $"امکان تکمیل مرجوعی برای کالای «{saleItem.Product.Name}» وجود ندارد.");
            }
        }

        _context.SaleReturns.Add(saleReturn);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("شماره سند مرجوعی تکراری است؛ لطفاً مجدداً تلاش کنید.");
        }

        _logger.LogInformation(
            "سند مرجوعی فروش {ReturnNumber} (Id={SaleReturnId}) برای فاکتور {SaleNumber} ثبت و به انبار بازگردانده شد.",
            saleReturn.ReturnNumber,
            saleReturn.Id,
            sale.SaleNumber);

        return (await GetByIdAsync(saleReturn.Id, cancellationToken))!;
    }

    public async Task<List<SaleReturnDto>> GetAllAsync(
        int? saleId = null,
        int? customerId = null,
        int? companyId = null,
        int? productId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SaleReturns.AsNoTracking();

        if (saleId.HasValue)
            query = query.Where(r => r.SaleId == saleId.Value);

        if (customerId.HasValue)
            query = query.Where(r => r.Sale.CustomerId == customerId.Value);

        if (companyId.HasValue)
            query = query.Where(r => r.Sale.CompanyId == companyId.Value);

        if (productId.HasValue)
        {
            query = query.Where(r => r.SaleReturnItems.Any(
                ri => ri.SaleItemAllocation.SaleItem.ProductId == productId.Value));
        }

        if (fromDate.HasValue)
        {
            var normalizedFrom = NormalizeToUtc(fromDate.Value);
            query = query.Where(r => r.ReturnDate >= normalizedFrom);
        }

        if (toDate.HasValue)
        {
            var normalizedTo = NormalizeToUtc(toDate.Value);
            query = query.Where(r => r.ReturnDate <= normalizedTo);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.ReturnNumber, pattern, LikeHelper.EscapeCharacter) ||
                EF.Functions.ILike(r.Sale.SaleNumber, pattern, LikeHelper.EscapeCharacter) ||
                (r.Sale.Customer != null && EF.Functions.ILike(r.Sale.Customer.Name, pattern, LikeHelper.EscapeCharacter)) ||
                (r.Sale.Company != null && EF.Functions.ILike(r.Sale.Company.Name, pattern, LikeHelper.EscapeCharacter)));
        }

        var saleReturns = await ProjectToSaleReturnDto(
                query
                    .OrderByDescending(r => r.ReturnDate)
                    .ThenByDescending(r => r.Id))
            .ToListAsync(cancellationToken);

        foreach (var saleReturn in saleReturns)
            PopulateCalculatedTotals(saleReturn);

        return saleReturns;
    }

    public async Task<SaleReturnDto?> GetByIdAsync(
        int saleReturnId,
        CancellationToken cancellationToken = default)
    {
        var saleReturn = await ProjectToSaleReturnDto(
                _context.SaleReturns
                    .AsNoTracking()
                    .Where(r => r.Id == saleReturnId))
            .FirstOrDefaultAsync(cancellationToken);

        if (saleReturn is not null)
            PopulateCalculatedTotals(saleReturn);

        return saleReturn;
    }

    private static IQueryable<SaleReturnDto> ProjectToSaleReturnDto(IQueryable<SaleReturn> query)
    {
        return query.Select(r => new SaleReturnDto
        {
            Id = r.Id,
            ReturnNumber = r.ReturnNumber,
            ReturnDate = r.ReturnDate,
            SaleId = r.SaleId,
            SaleNumber = r.Sale.SaleNumber,
            CustomerId = r.Sale.CustomerId,
            CustomerName = r.Sale.Customer != null ? r.Sale.Customer.Name : null,
            CompanyId = r.Sale.CompanyId,
            CompanyName = r.Sale.Company != null ? r.Sale.Company.Name : null,
            Description = r.Description,
            CreatedAt = r.CreatedAt,
            Items = r.SaleReturnItems
                .OrderBy(ri => ri.Id)
                .Select(ri => new SaleReturnItemDto
                {
                    Id = ri.Id,
                    SaleItemId = ri.SaleItemAllocation.SaleItemId,
                    SaleItemAllocationId = ri.SaleItemAllocationId,
                    StockLotId = ri.SaleItemAllocation.StockLotId,
                    PurchaseId = ri.SaleItemAllocation.StockLot.PurchaseItem.PurchaseId,
                    PurchaseNumber = ri.SaleItemAllocation.StockLot.PurchaseItem.Purchase.PurchaseNumber,
                    ProductId = ri.SaleItemAllocation.SaleItem.ProductId,
                    ProductName = ri.SaleItemAllocation.SaleItem.Product.Name,
                    ProductSku = ri.SaleItemAllocation.SaleItem.Product.Sku,
                    Unit = ri.SaleItemAllocation.SaleItem.Product.Unit,
                    Quantity = ri.Quantity,
                    UnitPurchasePrice = ri.SaleItemAllocation.UnitPurchasePrice,
                    UnitSalePrice = ri.SaleItemAllocation.UnitSalePrice,
                    Description = ri.Description
                })
                .ToList()
        });
    }

    private static void PopulateCalculatedTotals(SaleReturnDto saleReturn)
    {
        decimal totalRefund = 0m;
        decimal totalCost = 0m;

        foreach (var item in saleReturn.Items)
        {
            item.LineRefundAmount = Math.Round(item.Quantity * item.UnitSalePrice, 2, MidpointRounding.AwayFromZero);
            item.LineCostReturned = Math.Round(item.Quantity * item.UnitPurchasePrice, 2, MidpointRounding.AwayFromZero);
            item.LineProfitReversed = item.LineRefundAmount - item.LineCostReturned;

            totalRefund += item.LineRefundAmount;
            totalCost += item.LineCostReturned;
        }

        saleReturn.TotalRefundAmount = totalRefund;
        saleReturn.TotalCostReturned = totalCost;
        saleReturn.TotalProfitReversed = totalRefund - totalCost;
    }

    private async Task<string> GenerateReturnNumberAsync(CancellationToken cancellationToken)
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");

        while (true)
        {
            var randomPart = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var candidate = $"RET-{datePart}-{randomPart}";

            var exists = await _context.SaleReturns
                .AnyAsync(r => r.ReturnNumber == candidate, cancellationToken);

            if (!exists)
                return candidate;
        }
    }

    private static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
