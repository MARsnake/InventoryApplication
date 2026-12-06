namespace InventoryApplication.Application.DTOs.Suppliers;

public class CreateSupplierDto
{
    public required string Name { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }
}
