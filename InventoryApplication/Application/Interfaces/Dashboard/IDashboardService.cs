using InventoryApplication.Application.DTOs.Dashboard;

namespace InventoryApplication.Application.Interfaces.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<SalesRangeReportDto> GetSalesReportAsync(
        DateTime fromDate,
        DateTime toDate,
        SalesReportGroupBy groupBy = SalesReportGroupBy.Day,
        CancellationToken cancellationToken = default);
}
