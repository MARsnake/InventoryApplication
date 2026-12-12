namespace InventoryApplication.Application.DTOs.Companies;

public class CompanyDto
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

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int CustomersCount { get; set; }

    public int SalesCount { get; set; }
}
