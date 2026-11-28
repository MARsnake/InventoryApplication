
using InventoryApplication.Domain.Enum;
namespace InventoryApplication.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }

    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal Quantity { get; set; }
    public UnitType Unit { get; set; } = UnitType.Piece;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; } 

    // Foreign Key به SubCategory
    public int SubCategoryId { get; set; }
    public SubCategory SubCategory { get; set; } = null!;

    // تاریخچه قیمت
    public ICollection<ProductPriceHistory> ProductPriceHistories { get; set; }
        = new List<ProductPriceHistory>();
}