namespace InventoryApplication.Application.DTOs.Dashboard;

public class SalesRangeReportDto
{
    public DateTime FromDateUtc { get; set; }
    public DateTime ToDateUtc { get; set; }
    public SalesReportGroupBy GroupBy { get; set; }
    public SalesPeriodSummaryDto Summary { get; set; } = new();
    public List<SalesTrendPointDto> Breakdown { get; set; } = [];
}
