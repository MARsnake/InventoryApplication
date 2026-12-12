namespace InventoryApplication.Application.DTOs.Dashboard;

public class SalesPeriodSummaryDto
{
    public DateTime FromDateUtc { get; set; }
    public DateTime ToDateUtc { get; set; }
    public int SalesCount { get; set; }
    public decimal TotalItemsSold { get; set; }
    public decimal GrossSalesAmount { get; set; }
    public decimal TotalDiscountAmount { get; set; }
    public int ReturnsCount { get; set; }
    public decimal TotalItemsReturned { get; set; }
    public decimal ReturnsAmount { get; set; }
    public decimal NetSalesAmount { get; set; }
}
