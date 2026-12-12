using InventoryApplication.Application.DTOs.Dashboard;
using InventoryApplication.Application.Interfaces.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        CancellationToken cancellationToken = default)
    {
        var summary = await _dashboardService.GetSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("sales-report")]
    public async Task<ActionResult<SalesRangeReportDto>> GetSalesReport(
        [FromQuery, BindRequired] DateTime fromDate,
        [FromQuery, BindRequired] DateTime toDate,
        [FromQuery] SalesReportGroupBy groupBy = SalesReportGroupBy.Day,
        CancellationToken cancellationToken = default)
    {
        var report = await _dashboardService.GetSalesReportAsync(
            fromDate,
            toDate,
            groupBy,
            cancellationToken);

        return Ok(report);
    }
}
