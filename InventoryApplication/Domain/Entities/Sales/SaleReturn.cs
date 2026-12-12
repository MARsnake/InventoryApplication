namespace InventoryApplication.Domain.Entities.Sales;

public class SaleReturn
{
    public int Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public DateTime ReturnDate { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Key
    public int SaleId { get; set; }

    public Sale Sale { get; set; } = null!;

    // Navigation Property
    public ICollection<SaleReturnItem> SaleReturnItems { get; set; } = new List<SaleReturnItem>();
}
