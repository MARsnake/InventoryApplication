using InventoryApplication.Domain.Entities.Sales;

namespace InventoryApplication.Domain.Entities.CustomersAndCompanies;

public class Company
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Email { get; set; }

    public string? Website { get; set; }

    public string? NationalId { get; set; }

    public string? EconomicCode { get; set; }

    public string? RegistrationNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Customer> Customers { get; set; } = new List<Customer>();

    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}
