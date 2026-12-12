using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Inventory;

public class AdjustStockDto
{
    public int StockLotId { get; set; }

    public StockMovementType MovementType { get; set; }

    public decimal Quantity { get; set; }

    public required string Description { get; set; }
}
