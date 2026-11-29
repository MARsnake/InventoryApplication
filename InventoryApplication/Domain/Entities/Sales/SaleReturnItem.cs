using InventoryApplication.Domain.Entities.Inventory;

namespace InventoryApplication.Domain.Entities.Sales;

public class SaleReturnItem
{
    public int Id { get; set; }
    public decimal Quantity { get; set; }
    public string? Description { get; set; }

    // Foreign Keys
    public int SaleReturnId { get; set; }
    public SaleReturn SaleReturn { get; set; } = null!;

    public int SaleItemAllocationId { get; set; }
    public SaleItemAllocation SaleItemAllocation { get; set; } = null!;

    // Navigation Property
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
