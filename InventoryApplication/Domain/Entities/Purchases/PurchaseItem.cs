using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Products;

namespace InventoryApplication.Domain.Entities.Purchases;

public class PurchaseItem
{
    public int Id { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitBasePrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SuggestedSalePrice { get; set; }
    public bool IsGift { get; set; }
    public string? Description { get; set; }

    // Foreign Keys
    public int PurchaseId { get; set; }
    public Purchase Purchase { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Navigation Properties
    public StockLot? StockLot { get; set; }
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
