using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Services;

public interface IReportService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
    Task<SalesReportViewModel> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate);
}

/// <summary>
/// Generates KPIs for the Admin dashboard and date/product/status sales reports.
/// </summary>
public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReportService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var customers = await _userManager.GetUsersInRoleAsync(DbInitializer.CustomerRole);
        var totalProducts = await _db.Products.CountAsync();
        var totalOrders = await _db.Orders.CountAsync();
        var pendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
        var totalSales = await _db.Orders
            .Where(o => o.Status == OrderStatus.Delivered)
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

        var recentOrders = await _db.Orders
            .Include(o => o.User)
            .ThenInclude(u => u!.Profile)
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .ToListAsync();

        var lowStockProducts = await _db.Products
            .Where(p => p.IsActive && p.StockQuantity <= 10)
            .OrderBy(p => p.StockQuantity)
            .Take(6)
            .ToListAsync();

        return new AdminDashboardViewModel
        {
            TotalCustomers = customers.Count,
            TotalProducts = totalProducts,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            TotalDeliveredSales = totalSales,
            RecentOrders = recentOrders,
            LowStockProducts = lowStockProducts
        };
    }

    public async Task<SalesReportViewModel> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate)
    {
        var start = (fromDate ?? DateTime.UtcNow.AddDays(-30)).Date;
        var end = (toDate ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1);

        var ordersInRange = await _db.Orders
            .Include(o => o.Items)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end)
            .ToListAsync();

        var deliveredOrders = ordersInRange
            .Where(o => o.Status == OrderStatus.Delivered)
            .ToList();

        var dailySales = deliveredOrders
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new DailySalesRow
            {
                Date = g.Key,
                OrderCount = g.Count(),
                TotalRevenue = g.Sum(o => o.TotalAmount)
            })
            .OrderByDescending(r => r.Date)
            .ToList();

        var productSales = deliveredOrders
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.ProductId, i.ProductNameSnapshot })
            .Select(g => new ProductSalesRow
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductNameSnapshot,
                UnitsSold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
            })
            .OrderByDescending(p => p.Revenue)
            .ToList();

        var statusCounts = Enum.GetValues<OrderStatus>()
            .Select(s => new OrderStatusRow
            {
                Status = s,
                Count = ordersInRange.Count(o => o.Status == s),
                TotalAmount = ordersInRange.Where(o => o.Status == s).Sum(o => o.TotalAmount)
            })
            .ToList();

        return new SalesReportViewModel
        {
            FromDate = start,
            ToDate = end.Date,
            TotalDeliveredRevenue = deliveredOrders.Sum(o => o.TotalAmount),
            TotalDeliveredOrders = deliveredOrders.Count,
            DailySales = dailySales,
            ProductSales = productSales,
            OrderStatusBreakdown = statusCounts
        };
    }
}
