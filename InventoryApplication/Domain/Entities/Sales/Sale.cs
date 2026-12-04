using InventoryApplication.Domain.Entities.CustomersAndCompanies;

namespace InventoryApplication.Domain.Entities.Sales;

public class Sale
{
    public int Id { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Optional Buyer Foreign Keys (یکی باشه هیچی خودش باشه فقط کاستومر اگه با شرکت باشه میشه خریدار و مسئول خرید)
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    // Navigation Properties
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<SaleReturn> SaleReturns { get; set; } = new List<SaleReturn>();
}
