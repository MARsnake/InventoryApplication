using InventoryApplication.Domain.Entities.Sales;

namespace InventoryApplication.Domain.Entities.CustomersAndCompanies;

public class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    
    //fk به company
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    // Navigation Property
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}