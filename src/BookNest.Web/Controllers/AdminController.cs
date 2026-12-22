using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.Services;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Controllers;

[Authorize(Roles = DbInitializer.AdminRole)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly IOrderService _orderService;
    private readonly IReviewService _reviewService;
    private readonly IReportService _reportService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(
        ApplicationDbContext db,
        IFileStorageService fileStorage,
        IOrderService orderService,
        IReviewService reviewService,
        IReportService reportService,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _fileStorage = fileStorage;
        _orderService = orderService;
        _reviewService = reviewService;
        _reportService = reportService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = await _reportService.GetDashboardAsync();
        return View(vm);
    }

    // ==================== PRODUCTS ====================

    [HttpGet]
    public async Task<IActionResult> Products()
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        return View(new ProductFormViewModel
        {
            Categories = await GetCategorySelectListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct(ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategorySelectListAsync();
            return View(model);
        }

        string? savedImage = null;
        if (model.ImageFile is not null)
        {
            var upload = await _fileStorage.SaveProductImageAsync(model.ImageFile);
            if (!upload.Success)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Invalid image.");
                model.Categories = await GetCategorySelectListAsync();
                return View(model);
            }
            savedImage = upload.FileName;
        }

        var product = new Product
        {
            CategoryId = model.CategoryId,
            Name = model.Name.Trim(),
            ProductType = model.ProductType,
            Description = model.Description?.Trim(),
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            IsActive = model.IsActive,
            ImageFileName = savedImage,
            Author = model.ProductType == ProductType.Book ? model.Author?.Trim() : null,
            ISBN = model.ProductType == ProductType.Book ? model.ISBN?.Trim() : null,
            Publisher = model.ProductType == ProductType.Book ? model.Publisher?.Trim() : null,
            Brand = model.ProductType == ProductType.Stationery ? model.Brand?.Trim() : null,
            CreatedAt = DateTime.UtcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Product '{product.Name}' created.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        return View(new ProductFormViewModel
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            Name = product.Name,
            ProductType = product.ProductType,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            IsActive = product.IsActive,
            ExistingImageFileName = product.ImageFileName,
            Author = product.Author,
            ISBN = product.ISBN,
            Publisher = product.Publisher,
            Brand = product.Brand,
            Categories = await GetCategorySelectListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditProduct(ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategorySelectListAsync();
            return View(model);
        }

        var product = await _db.Products.FindAsync(model.Id);
        if (product is null) return NotFound();

        if (model.ImageFile is not null)
        {
            var upload = await _fileStorage.SaveProductImageAsync(model.ImageFile);
            if (!upload.Success)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Invalid image.");
                model.ExistingImageFileName = product.ImageFileName;
                model.Categories = await GetCategorySelectListAsync();
                return View(model);
            }

            _fileStorage.DeleteProductImage(product.ImageFileName);
            product.ImageFileName = upload.FileName;
        }

        product.CategoryId = model.CategoryId;
        product.Name = model.Name.Trim();
        product.ProductType = model.ProductType;
        product.Description = model.Description?.Trim();
        product.Price = model.Price;
        product.StockQuantity = model.StockQuantity;
        product.IsActive = model.IsActive;
        product.Author = model.ProductType == ProductType.Book ? model.Author?.Trim() : null;
        product.ISBN = model.ProductType == ProductType.Book ? model.ISBN?.Trim() : null;
        product.Publisher = model.ProductType == ProductType.Book ? model.Publisher?.Trim() : null;
        product.Brand = model.ProductType == ProductType.Stationery ? model.Brand?.Trim() : null;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' updated.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var hasOrders = await _db.OrderItems.AnyAsync(oi => oi.ProductId == id);
        if (hasOrders)
        {
            product.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"'{product.Name}' has past orders, so it was marked inactive instead of deleted.";
            return RedirectToAction(nameof(Products));
        }

        _fileStorage.DeleteProductImage(product.ImageFileName);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Product '{product.Name}' deleted.";
        return RedirectToAction(nameof(Products));
    }

    // ==================== CATEGORIES ====================

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    [HttpGet]
    public IActionResult CreateCategory()
    {
        return View(new CategoryFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var name = model.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name))
        {
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            return View(model);
        }

        _db.Categories.Add(new Category
        {
            Name = name,
            Description = model.Description?.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Category '{name}' created.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();

        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditCategory(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var category = await _db.Categories.FindAsync(model.Id);
        if (category is null) return NotFound();

        var name = model.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "Another category already uses this name.");
            return View(model);
        }

        category.Name = name;
        category.Description = model.Description?.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Category '{name}' updated.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();

        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            TempData["Error"] = $"Cannot delete '{category.Name}' because it still contains products.";
            return RedirectToAction(nameof(Categories));
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Category '{category.Name}' deleted.";
        return RedirectToAction(nameof(Categories));
    }

    // ==================== ORDERS ====================

    [HttpGet]
    public async Task<IActionResult> Orders(OrderStatus? status = null)
    {
        var query = _db.Orders
            .Include(o => o.User)
            .ThenInclude(u => u!.Profile)
            .Include(o => o.Payment)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        ViewBag.SelectedStatus = status;
        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _db.Orders
            .Include(o => o.User)
            .ThenInclude(u => u!.Profile)
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();

        ViewBag.AllowedNextStatuses = _orderService.GetAllowedNextStatuses(order.Status);
        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus newStatus)
    {
        var (success, message) = await _orderService.UpdateOrderStatusAsync(id, newStatus);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    // ==================== CUSTOMERS, REVIEWS, REPORTS ====================

    [HttpGet]
    public async Task<IActionResult> Customers()
    {
        var customerUsers = await _userManager.GetUsersInRoleAsync(DbInitializer.CustomerRole);
        var customerIds = customerUsers.Select(u => u.Id).ToHashSet();

        var profiles = await _db.CustomerProfiles
            .Where(p => customerIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId);

        var orderCounts = await _db.Orders
            .Where(o => customerIds.Contains(o.UserId))
            .GroupBy(o => o.UserId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        var rows = customerUsers.Select(u =>
        {
            profiles.TryGetValue(u.Id, out var profile);
            orderCounts.TryGetValue(u.Id, out var count);
            return new AdminCustomerRow
            {
                UserId = u.Id,
                FullName = profile?.FullName ?? "(No Name)",
                Email = u.Email ?? string.Empty,
                Phone = profile?.Phone ?? u.PhoneNumber,
                OrderCount = count,
                JoinedAt = profile?.CreatedAt ?? DateTime.UtcNow
            };
        }).OrderByDescending(r => r.JoinedAt).ToList();

        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Reviews()
    {
        var reviews = await _db.Reviews
            .Include(r => r.Product)
            .Include(r => r.User)
            .ThenInclude(u => u!.Profile)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(reviews);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleReviewVisibility(int id)
    {
        var (success, message) = await _reviewService.ToggleVisibilityAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Reviews));
    }

    [HttpGet]
    public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate)
    {
        var vm = await _reportService.GetSalesReportAsync(fromDate, toDate);
        return View(vm);
    }

    private async Task<IEnumerable<SelectListItem>> GetCategorySelectListAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();
    }
}
