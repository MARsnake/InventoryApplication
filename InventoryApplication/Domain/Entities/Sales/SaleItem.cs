using InventoryApplication.Domain.Entities.Products;

namespace InventoryApplication.Domain.Entities.Sales;

public class SaleItem
{
    public int Id { get; set; }

    public decimal Quantity { get; set; }

    public decimal SuggestedSalePrice { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal ActualSalePrice { get; set; }

    public string? Description { get; set; }

    // Foreign Keys
    public int SaleId { get; set; }

    public Sale Sale { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    // Navigation Property
    public ICollection<SaleItemAllocation> Allocations { get; set; } = new List<SaleItemAllocation>();
}
