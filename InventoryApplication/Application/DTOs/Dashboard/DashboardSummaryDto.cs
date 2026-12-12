namespace InventoryApplication.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public SalesPeriodSummaryDto Today { get; set; } = new();
    public SalesPeriodSummaryDto ThisMonth { get; set; } = new();
    public DashboardOperationsSummaryDto Operations { get; set; } = new();
}
