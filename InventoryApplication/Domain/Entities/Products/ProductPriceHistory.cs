namespace InventoryApplication.Domain.Entities.Products;

public class ProductPriceHistory
{
    public int Id { get; set; }
    public decimal? OldSalePrice { get; set; }
    public decimal NewSalePrice { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }

    // Foreign Key
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
