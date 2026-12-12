using InventoryApplication.Application.Common.Time;
using InventoryApplication.Application.DTOs.Dashboard;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Dashboard;
using InventoryApplication.Domain.Entities.Sales;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;

    public DashboardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var todayRange = IranDateTimeHelper.GetTodayRangeUtc(nowUtc);
        var monthRange = IranDateTimeHelper.GetCurrentPersianMonthRangeUtc(nowUtc);

        var todaySummary = await GetPeriodSummaryAsync(todayRange, cancellationToken);
        var monthSummary = await GetPeriodSummaryAsync(monthRange, cancellationToken);
        var operations = await GetOperationsSummaryAsync(cancellationToken);

        return new DashboardSummaryDto
        {
            Today = todaySummary,
            ThisMonth = monthSummary,
            Operations = operations
        };
    }

    public async Task<SalesRangeReportDto> GetSalesReportAsync(
        DateTime fromDate,
        DateTime toDate,
        SalesReportGroupBy groupBy = SalesReportGroupBy.Day,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(groupBy))
            throw new BusinessRuleException("نوع گروه‌بندی گزارش فروش معتبر نیست.");

        var range = IranDateTimeHelper.CreateRangeUtc(fromDate, toDate);
        var summary = await GetPeriodSummaryAsync(range, cancellationToken);
        var breakdown = await GetSalesBreakdownAsync(range, groupBy, cancellationToken);

        return new SalesRangeReportDto
        {
            FromDateUtc = range.StartUtc,
            ToDateUtc = range.EndUtc,
            GroupBy = groupBy,
            Summary = summary,
            Breakdown = breakdown
        };
    }

    private async Task<SalesPeriodSummaryDto> GetPeriodSummaryAsync(
        UtcDateRange range,
        CancellationToken cancellationToken)
    {
        var salesQuery = FilterSalesByRange(_context.Sales.AsNoTracking(), range);
        var salesCount = await salesQuery.CountAsync(cancellationToken);

        var saleItemTotals = await FilterSaleItemsByRange(_context.SaleItems.AsNoTracking(), range)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalItemsSold = g.Sum(si => si.Quantity),
                GrossSalesAmount = g.Sum(si => si.Quantity * si.ActualSalePrice),
                TotalDiscountAmount = g.Sum(si => si.Quantity * si.DiscountAmount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var returnsQuery = FilterSaleReturnsByRange(_context.SaleReturns.AsNoTracking(), range);
        var returnsCount = await returnsQuery.CountAsync(cancellationToken);

        var returnItemTotals = await FilterSaleReturnItemsByRange(_context.SaleReturnItems.AsNoTracking(), range)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalItemsReturned = g.Sum(ri => ri.Quantity),
                ReturnsAmount = g.Sum(ri => ri.Quantity * ri.SaleItemAllocation.UnitSalePrice)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var totalItemsSold = RoundQuantity(saleItemTotals?.TotalItemsSold ?? 0m);
        var grossSalesAmount = RoundMoney(saleItemTotals?.GrossSalesAmount ?? 0m);
        var totalDiscountAmount = RoundMoney(saleItemTotals?.TotalDiscountAmount ?? 0m);

        var totalItemsReturned = RoundQuantity(returnItemTotals?.TotalItemsReturned ?? 0m);
        var returnsAmount = RoundMoney(returnItemTotals?.ReturnsAmount ?? 0m);

        return new SalesPeriodSummaryDto
        {
            FromDateUtc = range.StartUtc,
            ToDateUtc = range.EndUtc,
            SalesCount = salesCount,
            TotalItemsSold = totalItemsSold,
            GrossSalesAmount = grossSalesAmount,
            TotalDiscountAmount = totalDiscountAmount,
            ReturnsCount = returnsCount,
            TotalItemsReturned = totalItemsReturned,
            ReturnsAmount = returnsAmount,
            NetSalesAmount = grossSalesAmount - returnsAmount
        };
    }

    private async Task<List<SalesTrendPointDto>> GetSalesBreakdownAsync(
        UtcDateRange range,
        SalesReportGroupBy groupBy,
        CancellationToken cancellationToken)
    {
        var saleEntries = await FilterSalesByRange(_context.Sales.AsNoTracking(), range)
            .Select(s => new
            {
                s.SaleDate,
                GrossAmount = s.SaleItems.Sum(si => si.Quantity * si.ActualSalePrice)
            })
            .ToListAsync(cancellationToken);

        var returnEntries = await FilterSaleReturnsByRange(_context.SaleReturns.AsNoTracking(), range)
            .Select(r => new
            {
                r.ReturnDate,
                ReturnAmount = r.SaleReturnItems.Sum(ri => ri.Quantity * ri.SaleItemAllocation.UnitSalePrice)
            })
            .ToListAsync(cancellationToken);

        var buckets = new Dictionary<DateTime, (int SalesCount, decimal GrossAmount, decimal ReturnAmount)>();

        foreach (var sale in saleEntries)
        {
            var bucketStart = GetBucketStartUtc(sale.SaleDate, groupBy);
            buckets.TryGetValue(bucketStart, out var current);
            buckets[bucketStart] = (current.SalesCount + 1, current.GrossAmount + sale.GrossAmount, current.ReturnAmount);
        }

        foreach (var ret in returnEntries)
        {
            var bucketStart = GetBucketStartUtc(ret.ReturnDate, groupBy);
            buckets.TryGetValue(bucketStart, out var current);
            buckets[bucketStart] = (current.SalesCount, current.GrossAmount, current.ReturnAmount + ret.ReturnAmount);
        }

        return buckets
            .OrderBy(kvp => kvp.Key)
            .Select(kvp =>
            {
                var gross = RoundMoney(kvp.Value.GrossAmount);
                var returns = RoundMoney(kvp.Value.ReturnAmount);

                return new SalesTrendPointDto
                {
                    PeriodStartUtc = kvp.Key,
                    PersianDateLabel = groupBy == SalesReportGroupBy.Month
                        ? IranDateTimeHelper.ToPersianYearMonthLabel(kvp.Key)
                        : IranDateTimeHelper.ToPersianDateLabel(kvp.Key),
                    SalesCount = kvp.Value.SalesCount,
                    GrossSalesAmount = gross,
                    ReturnsAmount = returns,
                    NetSalesAmount = gross - returns
                };
            })
            .ToList();
    }

    private async Task<DashboardOperationsSummaryDto> GetOperationsSummaryAsync(
        CancellationToken cancellationToken)
    {
        var activeProductsCount = await _context.Products
            .AsNoTracking()
            .CountAsync(p => p.IsActive, cancellationToken);

        var outOfStockActiveProductsCount = await _context.Products
            .AsNoTracking()
            .CountAsync(
                p => p.IsActive && !p.PurchaseItems.Any(pi => pi.StockLot != null && pi.StockLot.RemainingQuantity > 0),
                cancellationToken);

        var pendingPurchasesCount = await _context.Purchases
            .AsNoTracking()
            .CountAsync(p => p.Status == PurchaseStatus.Pending, cancellationToken);

        return new DashboardOperationsSummaryDto
        {
            ActiveProductsCount = activeProductsCount,
            OutOfStockActiveProductsCount = outOfStockActiveProductsCount,
            PendingPurchasesCount = pendingPurchasesCount
        };
    }

    private static DateTime GetBucketStartUtc(DateTime utcDateTime, SalesReportGroupBy groupBy) =>
        groupBy == SalesReportGroupBy.Month
            ? IranDateTimeHelper.GetPersianMonthStartUtc(utcDateTime)
            : IranDateTimeHelper.GetIranDayStartUtc(utcDateTime);

    private static IQueryable<Sale> FilterSalesByRange(IQueryable<Sale> query, UtcDateRange range) =>
        range.IsEndExclusive
            ? query.Where(s => s.SaleDate >= range.StartUtc && s.SaleDate < range.EndUtc)
            : query.Where(s => s.SaleDate >= range.StartUtc && s.SaleDate <= range.EndUtc);

    private static IQueryable<SaleItem> FilterSaleItemsByRange(IQueryable<SaleItem> query, UtcDateRange range) =>
        range.IsEndExclusive
            ? query.Where(si => si.Sale.SaleDate >= range.StartUtc && si.Sale.SaleDate < range.EndUtc)
            : query.Where(si => si.Sale.SaleDate >= range.StartUtc && si.Sale.SaleDate <= range.EndUtc);

    private static IQueryable<SaleReturn> FilterSaleReturnsByRange(IQueryable<SaleReturn> query, UtcDateRange range) =>
        range.IsEndExclusive
            ? query.Where(r => r.ReturnDate >= range.StartUtc && r.ReturnDate < range.EndUtc)
            : query.Where(r => r.ReturnDate >= range.StartUtc && r.ReturnDate <= range.EndUtc);

    private static IQueryable<SaleReturnItem> FilterSaleReturnItemsByRange(IQueryable<SaleReturnItem> query, UtcDateRange range) =>
        range.IsEndExclusive
            ? query.Where(ri => ri.SaleReturn.ReturnDate >= range.StartUtc && ri.SaleReturn.ReturnDate < range.EndUtc)
            : query.Where(ri => ri.SaleReturn.ReturnDate >= range.StartUtc && ri.SaleReturn.ReturnDate <= range.EndUtc);

    private static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal RoundQuantity(decimal value) =>
        Math.Round(value, 3, MidpointRounding.AwayFromZero);
}
