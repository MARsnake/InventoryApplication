using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.Common.Time;
using InventoryApplication.Application.DTOs.Inventory;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Inventory;
using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryApplication.Application.Services.Inventory;

public class InventoryService : IInventoryService
{
    private readonly AppDbContext _context;
    private readonly IValidator<AdjustStockDto> _adjustStockValidator;
    private readonly IValidator<UpdateProductSalePriceDto> _updatePriceValidator;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        AppDbContext context,
        IValidator<AdjustStockDto> adjustStockValidator,
        IValidator<UpdateProductSalePriceDto> updatePriceValidator,
        ILogger<InventoryService> logger)
    {
        _context = context;
        _adjustStockValidator = adjustStockValidator;
        _updatePriceValidator = updatePriceValidator;
        _logger = logger;
    }

    public async Task<List<StockLotDto>> GetStockLotsAsync(
        int? productId = null,
        int? supplierId = null,
        bool? onlyAvailable = null,
        bool? isGift = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockLots.AsNoTracking();

        if (productId.HasValue)
            query = query.Where(l => l.PurchaseItem.ProductId == productId.Value);

        if (supplierId.HasValue)
            query = query.Where(l => l.PurchaseItem.Purchase.SupplierId == supplierId.Value);

        if (onlyAvailable.HasValue)
        {
            query = onlyAvailable.Value
                ? query.Where(l => l.RemainingQuantity > 0)
                : query.Where(l => l.RemainingQuantity == 0);
        }

        if (isGift.HasValue)
            query = query.Where(l => l.PurchaseItem.IsGift == isGift.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var rawPattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            var normalizedSearch = PersianTextNormalizer.Normalize(searchTerm);
            var normalizedPattern = $"%{LikeHelper.EscapeLikePattern(normalizedSearch)}%";

            query = query.Where(l =>
                EF.Functions.ILike(l.PurchaseItem.Product.NormalizedName, normalizedPattern, LikeHelper.EscapeCharacter) ||
                EF.Functions.ILike(l.PurchaseItem.Product.Sku, rawPattern, LikeHelper.EscapeCharacter) ||
                EF.Functions.ILike(l.PurchaseItem.Purchase.PurchaseNumber, rawPattern, LikeHelper.EscapeCharacter) ||
                EF.Functions.ILike(l.PurchaseItem.Purchase.Supplier.Name, rawPattern, LikeHelper.EscapeCharacter));
        }

        return await ProjectToStockLotDto(
                query
                    .OrderByDescending(l => l.PurchaseItem.Purchase.PurchaseDate)
                    .ThenByDescending(l => l.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<StockLotDto?> GetStockLotByIdAsync(
        int stockLotId,
        CancellationToken cancellationToken = default)
    {
        return await ProjectToStockLotDto(
                _context.StockLots
                    .AsNoTracking()
                    .Where(l => l.Id == stockLotId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<StockLotDto>> UpdateProductSalePriceAsync(
        UpdateProductSalePriceDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updatePriceValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId, cancellationToken);

        if (product is null)
            throw new NotFoundException("محصول", dto.ProductId);

        if (!product.IsActive)
            throw new BusinessRuleException($"محصول «{product.Name}» غیرفعال است و امکان تغییر قیمت آن وجود ندارد.");

        var activeLots = await _context.StockLots
            .Where(l => l.PurchaseItem.ProductId == dto.ProductId && l.RemainingQuantity > 0)
            .OrderBy(l => l.CreatedAt)
            .ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);

        if (activeLots.Count == 0)
        {
            throw new BusinessRuleException(
                $"برای کالای «{product.Name}» هیچ محموله دارای موجودی در انبار وجود ندارد؛ قیمت‌گذاری پس از ورود محموله انجام می‌شود.");
        }

        var activeLotIds = activeLots.Select(l => l.Id).ToList();

        var latestPurchasePricesByLotId = await _context.StockLots
            .AsNoTracking()
            .Where(l => activeLotIds.Contains(l.Id))
            .Select(l => new
            {
                l.Id,
                LatestPurchasePrice = l.PriceHistories
                    .OrderByDescending(h => h.ChangedAt)
                    .ThenByDescending(h => h.Id)
                    .Select(h => (decimal?)h.NewPurchasePrice)
                    .FirstOrDefault()
            })
            .ToDictionaryAsync(
                x => x.Id,
                x => x.LatestPurchasePrice,
                cancellationToken);

        var newSalePrice = Math.Round(dto.NewSuggestedSalePrice, 2, MidpointRounding.AwayFromZero);
        var explicitMarketPurchasePrice = dto.NewMarketPurchasePrice.HasValue
            ? Math.Round(dto.NewMarketPurchasePrice.Value, 2, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        var description = NormalizeDescription(dto.Description)
            ?? "به‌روزرسانی قیمت فروش محموله‌های موجود کالا";

        var now = DateTime.UtcNow;
        var changedCount = 0;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var lot in activeLots)
        {
            var oldReferencePurchasePrice = latestPurchasePricesByLotId.TryGetValue(lot.Id, out var latestPrice) && latestPrice.HasValue
                ? latestPrice.Value
                : lot.PurchasePrice;

            var newReferencePurchasePrice = explicitMarketPurchasePrice ?? oldReferencePurchasePrice;
            var oldSalePrice = lot.SuggestedSalePrice;

            if (oldSalePrice == newSalePrice && oldReferencePurchasePrice == newReferencePurchasePrice)
                continue;

            // قیمت خرید فاکتور (lot.PurchasePrice) قفل می‌ماند و فقط قیمت فروش پیشنهادی روی محموله تغییر می‌کند.
            lot.SuggestedSalePrice = newSalePrice;
            lot.UpdatedAt = now;

            _context.ProductPriceHistories.Add(new ProductPriceHistory
            {
                StockLotId = lot.Id,
                OldPurchasePrice = oldReferencePurchasePrice,
                NewPurchasePrice = newReferencePurchasePrice,
                OldSalePrice = oldSalePrice,
                NewSalePrice = newSalePrice,
                ChangedAt = now,
                Description = description
            });

            changedCount++;
        }

        if (changedCount == 0)
            throw new BusinessRuleException("قیمت فروش و قیمت خرید روز نسبت به مقادیر فعلی هیچ تغییری نکرده است.");

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "قیمت فروش کالای {ProductName} (Id={ProductId}) روی {ChangedCount} محموله فعال به {NewSalePrice} تغییر یافت.",
            product.Name,
            product.Id,
            changedCount,
            newSalePrice);

        return await ProjectToStockLotDto(
                _context.StockLots
                    .AsNoTracking()
                    .Where(l => activeLotIds.Contains(l.Id))
                    .OrderBy(l => l.PurchaseItem.Purchase.PurchaseDate)
                    .ThenBy(l => l.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<StockLotDto> AdjustStockAsync(
        AdjustStockDto dto,
        CancellationToken cancellationToken = default)
    {
        await _adjustStockValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var lot = await _context.StockLots
            .Include(l => l.PurchaseItem)
                .ThenInclude(pi => pi.Product)
            .FirstOrDefaultAsync(l => l.Id == dto.StockLotId, cancellationToken);

        if (lot is null)
            throw new NotFoundException("محموله انبار", dto.StockLotId);

        var quantity = Math.Round(dto.Quantity, 3, MidpointRounding.AwayFromZero);
        if (quantity <= 0m)
            throw new BusinessRuleException("مقدار تعدیل موجودی پس از گرد شدن باید بزرگ‌تر از صفر باشد.");

        var description = dto.Description.Trim();
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        if (dto.MovementType == StockMovementType.AdjustmentOut)
        {
            if (lot.RemainingQuantity < quantity)
            {
                throw new BusinessRuleException(
                    $"مقدار کاهش واردشده ({quantity}) بیشتر از موجودی فعلی این محموله ({lot.RemainingQuantity}) است.");
            }

            lot.RemainingQuantity -= quantity;
        }
        else
        {
            lot.RemainingQuantity += quantity;
        }

        lot.UpdatedAt = now;

        _context.StockMovements.Add(new StockMovement
        {
            StockLotId = lot.Id,
            MovementType = dto.MovementType,
            Quantity = quantity,
            CreatedAt = now,
            Description = description
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "تعدیل موجودی ({MovementType}) به مقدار {Quantity} روی محموله {StockLotId} (کالای {ProductName}) ثبت شد.",
            dto.MovementType,
            quantity,
            lot.Id,
            lot.PurchaseItem.Product.Name);

        return (await GetStockLotByIdAsync(lot.Id, cancellationToken))!;
    }

    public async Task<List<StockMovementDto>> GetStockMovementsAsync(
        int? productId = null,
        int? stockLotId = null,
        StockMovementType? movementType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockMovements.AsNoTracking();

        if (productId.HasValue)
            query = query.Where(m => m.StockLot.PurchaseItem.ProductId == productId.Value);

        if (stockLotId.HasValue)
            query = query.Where(m => m.StockLotId == stockLotId.Value);

        if (movementType.HasValue)
            query = query.Where(m => m.MovementType == movementType.Value);

        IranDateTimeHelper.ValidateOptionalRange(fromDate, toDate);

        if (fromDate.HasValue)
        {
            var normalizedFrom = IranDateTimeHelper.GetFromUtc(fromDate.Value);
            query = query.Where(m => m.CreatedAt >= normalizedFrom);
        }

        if (toDate.HasValue)
        {
            var (endUtc, isExclusive) = IranDateTimeHelper.GetToUtcBound(toDate.Value);
            query = isExclusive
                ? query.Where(m => m.CreatedAt < endUtc)
                : query.Where(m => m.CreatedAt <= endUtc);
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Select(m => new StockMovementDto
            {
                Id = m.Id,
                StockLotId = m.StockLotId,
                MovementType = m.MovementType,
                Quantity = m.Quantity,
                CreatedAt = m.CreatedAt,
                Description = m.Description,
                ProductId = m.StockLot.PurchaseItem.ProductId,
                ProductName = m.StockLot.PurchaseItem.Product.Name,
                ProductSku = m.StockLot.PurchaseItem.Product.Sku,
                Unit = m.StockLot.PurchaseItem.Product.Unit,
                PurchaseId = m.StockLot.PurchaseItem.PurchaseId,
                PurchaseNumber = m.StockLot.PurchaseItem.Purchase.PurchaseNumber,
                PurchaseItemId = m.PurchaseItemId,
                SaleItemAllocationId = m.SaleItemAllocationId,
                SaleReturnItemId = m.SaleReturnItemId
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductPriceHistoryDto>> GetPriceHistoryAsync(
        int? productId = null,
        int? stockLotId = null,
        int? supplierId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ProductPriceHistories.AsNoTracking();

        if (productId.HasValue)
            query = query.Where(h => h.StockLot.PurchaseItem.ProductId == productId.Value);

        if (stockLotId.HasValue)
            query = query.Where(h => h.StockLotId == stockLotId.Value);

        if (supplierId.HasValue)
            query = query.Where(h => h.StockLot.PurchaseItem.Purchase.SupplierId == supplierId.Value);

        IranDateTimeHelper.ValidateOptionalRange(fromDate, toDate);

        if (fromDate.HasValue)
        {
            var normalizedFrom = IranDateTimeHelper.GetFromUtc(fromDate.Value);
            query = query.Where(h => h.ChangedAt >= normalizedFrom);
        }

        if (toDate.HasValue)
        {
            var (endUtc, isExclusive) = IranDateTimeHelper.GetToUtcBound(toDate.Value);
            query = isExclusive
                ? query.Where(h => h.ChangedAt < endUtc)
                : query.Where(h => h.ChangedAt <= endUtc);
        }

        return await query
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.Id)
            .Select(h => new ProductPriceHistoryDto
            {
                Id = h.Id,
                StockLotId = h.StockLotId,
                ProductId = h.StockLot.PurchaseItem.ProductId,
                ProductName = h.StockLot.PurchaseItem.Product.Name,
                ProductSku = h.StockLot.PurchaseItem.Product.Sku,
                PurchaseId = h.StockLot.PurchaseItem.PurchaseId,
                PurchaseNumber = h.StockLot.PurchaseItem.Purchase.PurchaseNumber,
                SupplierId = h.StockLot.PurchaseItem.Purchase.SupplierId,
                SupplierName = h.StockLot.PurchaseItem.Purchase.Supplier.Name,
                InvoicePurchasePrice = h.StockLot.PurchasePrice,
                OldPurchasePrice = h.OldPurchasePrice,
                NewPurchasePrice = h.NewPurchasePrice,
                OldSalePrice = h.OldSalePrice,
                NewSalePrice = h.NewSalePrice,
                ChangedAt = h.ChangedAt,
                Description = h.Description
            })
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<StockLotDto> ProjectToStockLotDto(IQueryable<StockLot> query)
    {
        return query.Select(l => new StockLotDto
        {
            Id = l.Id,
            ProductId = l.PurchaseItem.ProductId,
            ProductName = l.PurchaseItem.Product.Name,
            ProductSku = l.PurchaseItem.Product.Sku,
            Unit = l.PurchaseItem.Product.Unit,
            PurchaseId = l.PurchaseItem.PurchaseId,
            PurchaseItemId = l.PurchaseItemId,
            PurchaseNumber = l.PurchaseItem.Purchase.PurchaseNumber,
            PurchaseDate = l.PurchaseItem.Purchase.PurchaseDate,
            SupplierId = l.PurchaseItem.Purchase.SupplierId,
            SupplierName = l.PurchaseItem.Purchase.Supplier.Name,
            InitialQuantity = l.InitialQuantity,
            RemainingQuantity = l.RemainingQuantity,
            UnitBasePrice = l.PurchaseItem.UnitBasePrice,
            DiscountPercent = l.PurchaseItem.DiscountPercent,
            DiscountAmount = l.PurchaseItem.DiscountAmount,
            PurchasePrice = l.PurchasePrice,
            LatestMarketPurchasePrice = l.PriceHistories
                .OrderByDescending(h => h.ChangedAt)
                .ThenByDescending(h => h.Id)
                .Select(h => (decimal?)h.NewPurchasePrice)
                .FirstOrDefault() ?? l.PurchasePrice,
            SuggestedSalePrice = l.SuggestedSalePrice,
            IsGift = l.PurchaseItem.IsGift,
            CreatedAt = l.CreatedAt,
            UpdatedAt = l.UpdatedAt
        });
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
