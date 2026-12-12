namespace InventoryApplication.Application.DTOs.Dashboard;

public class SalesTrendPointDto
{
    public DateTime PeriodStartUtc { get; set; }
    public string PersianDateLabel { get; set; } = string.Empty;
    public int SalesCount { get; set; }
    public decimal GrossSalesAmount { get; set; }
    public decimal ReturnsAmount { get; set; }
    public decimal NetSalesAmount { get; set; }
}
