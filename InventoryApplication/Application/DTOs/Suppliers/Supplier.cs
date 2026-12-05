namespace InventoryApplication.Application.DTOs.Suppliers;

public class Supplier
{
    public int SupplierId { get; set; }
    public required string SupplierName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    
}