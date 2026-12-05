namespace InventoryApplication.Domain.Entities.Products;

public class SubCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Key
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    // Navigation Property
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
