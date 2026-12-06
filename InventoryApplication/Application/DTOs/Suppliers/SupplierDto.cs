namespace InventoryApplication.Application.DTOs.Suppliers;

public class SupplierDto
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int PurchasesCount { get; set; }
}
