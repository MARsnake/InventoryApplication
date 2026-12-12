namespace InventoryApplication.Application.DTOs.Dashboard;

public class DashboardOperationsSummaryDto
{
    public int ActiveProductsCount { get; set; }
    public int OutOfStockActiveProductsCount { get; set; }
    public int PendingPurchasesCount { get; set; }
}
