using InventoryApplication.Domain.Entities.Purchases;
using InventoryApplication.Domain.Entities.Sales;

namespace InventoryApplication.Domain.Entities.Inventory;

public class StockLot
{
    public int Id { get; set; }
    public decimal InitialQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SuggestedSalePrice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Key (1-to-1 with PurchaseItem; Product is accessed via PurchaseItem.Product)
    public int PurchaseItemId { get; set; }
    public PurchaseItem PurchaseItem { get; set; } = null!;

    // Navigation Properties
    public ICollection<SaleItemAllocation> SaleItemAllocations { get; set; } = new List<SaleItemAllocation>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
