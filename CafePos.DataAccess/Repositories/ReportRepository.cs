using CafePos.Entities;
using Dapper;

namespace CafePos.DataAccess.Repositories;

public interface IReportRepository
{
    Task<DailyRevenueReport> GetDailyReportAsync(DateTime date);
}

public class ReportRepository : IReportRepository
{
    private readonly DbConnectionFactory _factory;

    public ReportRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<DailyRevenueReport> GetDailyReportAsync(DateTime date)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        using var conn = _factory.CreateConnection();
        conn.Open();

        const string summarySql = @"
SELECT
    ISNULL(SUM(p.TotalPaid), 0) AS TotalRevenue,
    ISNULL(SUM(p.CashAmount), 0) AS CashRevenue,
    ISNULL(SUM(p.CardAmount), 0) AS CardRevenue,
    ISNULL(SUM(o.DiscountAmount), 0) AS TotalDiscount,
    COUNT(o.Id) AS OrderCount
FROM dbo.Orders o
INNER JOIN dbo.Payments p ON p.OrderId = o.Id
WHERE o.Status = 1 AND p.PaidAt >= @StartDate AND p.PaidAt < @EndDate;";

        var report = await conn.QuerySingleAsync<DailyRevenueReport>(summarySql, new { StartDate = startDate, EndDate = endDate });
        report.ReportDate = startDate;

        report.OpenOrderCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Orders WHERE Status = 0");

        const string categorySql = @"
SELECT
    c.Name AS CategoryName,
    c.ColorHex,
    SUM(oi.Quantity) AS TotalQuantity,
    SUM(oi.Quantity * oi.UnitPrice) AS TotalRevenue
FROM dbo.OrderItems oi
INNER JOIN dbo.Orders o ON o.Id = oi.OrderId
INNER JOIN dbo.Payments pay ON pay.OrderId = o.Id
INNER JOIN dbo.Products p ON p.Id = oi.ProductId
INNER JOIN dbo.Categories c ON c.Id = p.CategoryId
WHERE o.Status = 1 AND pay.PaidAt >= @StartDate AND pay.PaidAt < @EndDate
GROUP BY c.Name, c.ColorHex
ORDER BY TotalRevenue DESC;";

        var catSales = (await conn.QueryAsync<CategorySalesItem>(categorySql, new { StartDate = startDate, EndDate = endDate })).ToList();
        var catTotal = catSales.Sum(x => x.TotalRevenue);
        foreach (var item in catSales)
        {
            item.Percentage = catTotal > 0 ? Math.Round((double)(item.TotalRevenue / catTotal) * 100, 1) : 0;
        }
        report.CategorySales = catSales;

        const string topProductsSql = @"
SELECT TOP 8
    p.Name AS ProductName,
    c.Name AS CategoryName,
    SUM(oi.Quantity) AS TotalQuantity,
    SUM(oi.Quantity * oi.UnitPrice) AS TotalRevenue
FROM dbo.OrderItems oi
INNER JOIN dbo.Orders o ON o.Id = oi.OrderId
INNER JOIN dbo.Payments pay ON pay.OrderId = o.Id
INNER JOIN dbo.Products p ON p.Id = oi.ProductId
INNER JOIN dbo.Categories c ON c.Id = p.CategoryId
WHERE o.Status = 1 AND pay.PaidAt >= @StartDate AND pay.PaidAt < @EndDate
GROUP BY p.Name, c.Name
ORDER BY TotalQuantity DESC, TotalRevenue DESC;";

        report.TopProducts = (await conn.QueryAsync<TopProductItem>(topProductsSql, new { StartDate = startDate, EndDate = endDate })).ToList();

        const string closedOrdersSql = @"
SELECT
    o.Id AS OrderId,
    t.Name AS TableName,
    pay.PaidAt AS ClosedAt,
    pay.TotalPaid AS TotalAmount,
    pay.Method AS PaymentMethod
FROM dbo.Orders o
INNER JOIN dbo.Payments pay ON pay.OrderId = o.Id
INNER JOIN dbo.DiningTables t ON t.Id = o.TableId
WHERE o.Status = 1 AND pay.PaidAt >= @StartDate AND pay.PaidAt < @EndDate
ORDER BY pay.PaidAt DESC;";

        report.ClosedOrders = (await conn.QueryAsync<ClosedOrderSummary>(closedOrdersSql, new { StartDate = startDate, EndDate = endDate })).ToList();

        return report;
    }
}
