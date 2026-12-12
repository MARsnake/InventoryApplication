using InventoryApplication.Application.DTOs.Inventory;
using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.Interfaces.Inventory;

public interface IInventoryService
{
    Task<List<StockLotDto>> GetStockLotsAsync(
        int? productId = null,
        int? supplierId = null,
        bool? onlyAvailable = null,
        bool? isGift = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    Task<StockLotDto?> GetStockLotByIdAsync(
        int stockLotId,
        CancellationToken cancellationToken = default);

    Task<List<StockLotDto>> UpdateProductSalePriceAsync(
        UpdateProductSalePriceDto dto,
        CancellationToken cancellationToken = default);

    Task<StockLotDto> AdjustStockAsync(
        AdjustStockDto dto,
        CancellationToken cancellationToken = default);

    Task<List<StockMovementDto>> GetStockMovementsAsync(
        int? productId = null,
        int? stockLotId = null,
        StockMovementType? movementType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    Task<List<ProductPriceHistoryDto>> GetPriceHistoryAsync(
        int? productId = null,
        int? stockLotId = null,
        int? supplierId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);
}
