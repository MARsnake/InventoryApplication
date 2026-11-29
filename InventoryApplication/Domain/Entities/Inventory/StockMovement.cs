using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Domain.Entities;

public class StockMovement
{
    public int Id { get; set; }
    public StockMovementType MovementType { get; set; }
    public decimal Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }

    // Required Foreign Key (Product is accessed via StockLot.PurchaseItem.Product)
    public int StockLotId { get; set; }
    public StockLot StockLot { get; set; } = null!;

    // Optional Source Foreign Keys (at most one matches MovementType)
    public int? PurchaseItemId { get; set; }
    public PurchaseItem? PurchaseItem { get; set; }

    public int? SaleItemAllocationId { get; set; }
    public SaleItemAllocation? SaleItemAllocation { get; set; }

    public int? SaleReturnItemId { get; set; }
    public SaleReturnItem? SaleReturnItem { get; set; }
}
