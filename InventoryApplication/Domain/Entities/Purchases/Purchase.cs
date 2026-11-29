using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Domain.Entities.Purchases;

public class Purchase
{
    public int Id { get; set; }
    public string PurchaseNumber { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public PurchaseStatus Status { get; set; } = PurchaseStatus.Pending;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign Key
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    // Navigation  Property
    public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
}
