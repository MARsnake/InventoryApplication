using InventoryApplication.Domain.Entities.Purchases;
using InventoryApplication.Domain.Entities.Sales;
using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Domain.Entities.Products;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }

    public decimal? SalePrice { get; set; }
    public UnitType Unit { get; set; } = UnitType.Piece;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign Key (Category is accessed via SubCategory.Category)
    public int SubCategoryId { get; set; }
    public SubCategory SubCategory { get; set; } = null!;

    // Navigation Properties
    public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<ProductPriceHistory> ProductPriceHistories { get; set; } = new List<ProductPriceHistory>();
}
