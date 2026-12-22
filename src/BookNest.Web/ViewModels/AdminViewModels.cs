using System.ComponentModel.DataAnnotations;
using BookNest.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookNest.Web.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public decimal TotalDeliveredSales { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStockProducts { get; set; } = new();
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required, MaxLength(180)]
    [Display(Name = "Product Name")]
    public string Name { get; set; } = string.Empty;

    [Required, Display(Name = "Product Type")]
    public ProductType ProductType { get; set; } = ProductType.Book;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required, Range(0, 1000000, ErrorMessage = "Price must be 0 or greater.")]
    [Display(Name = "Price (PKR)")]
    public decimal Price { get; set; }

    [Required, Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    [Display(Name = "Stock Quantity")]
    public int StockQuantity { get; set; }

    [Display(Name = "Available for Sale")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Product Image (JPG/PNG/WEBP, max 2 MB)")]
    public IFormFile? ImageFile { get; set; }

    public string? ExistingImageFileName { get; set; }

    [MaxLength(120)]
    public string? Author { get; set; }

    [MaxLength(30)]
    public string? ISBN { get; set; }

    [MaxLength(120)]
    public string? Publisher { get; set; }

    [MaxLength(100)]
    public string? Brand { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class AdminCustomerRow
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int OrderCount { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class SalesReportViewModel
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal TotalDeliveredRevenue { get; set; }
    public int TotalDeliveredOrders { get; set; }
    public List<DailySalesRow> DailySales { get; set; } = new();
    public List<ProductSalesRow> ProductSales { get; set; } = new();
    public List<OrderStatusRow> OrderStatusBreakdown { get; set; } = new();
}

public class DailySalesRow
{
    public DateTime Date { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class ProductSalesRow
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int UnitsSold { get; set; }
    public decimal Revenue { get; set; }
}

public class OrderStatusRow
{
    public OrderStatus Status { get; set; }
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
}
