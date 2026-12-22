using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.Services;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Controllers;

public class ProductsController : Controller
{
    private const int PageSize = 9;

    private readonly ApplicationDbContext _db;
    private readonly IReviewService _reviewService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProductsController(
        ApplicationDbContext db,
        IReviewService reviewService,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _reviewService = reviewService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, string? sort, int page = 1)
    {
        if (page < 1) page = 1;

        var query = _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Name.Contains(term)
                                  || (p.Author != null && p.Author.Contains(term))
                                  || (p.Brand != null && p.Brand.Contains(term)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        if (page > totalPages) page = totalPages;

        var products = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

        return View(new ProductListViewModel
        {
            Products = products,
            Categories = categories,
            Search = search,
            CategoryId = categoryId,
            Sort = sort,
            CurrentPage = page,
            TotalPages = totalPages,
            TotalItems = totalItems
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        if (product is null)
            return NotFound();

        var reviews = await _db.Reviews
            .Include(r => r.User)
            .ThenInclude(u => u!.Profile)
            .Where(r => r.ProductId == id && !r.IsHidden)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var avgRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;

        var canReview = false;
        var hasAlreadyReviewed = false;
        var userId = _userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(userId))
        {
            hasAlreadyReviewed = await _db.Reviews
                .AnyAsync(r => r.UserId == userId && r.ProductId == id);
            canReview = !hasAlreadyReviewed && await _reviewService.CanCustomerReviewAsync(userId, id);
        }

        return View(new ProductDetailsViewModel
        {
            Product = product,
            VisibleReviews = reviews,
            AverageRating = avgRating,
            CanReview = canReview,
            HasAlreadyReviewed = hasAlreadyReviewed,
            NewReview = new ReviewCreateViewModel { ProductId = id }
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> AddReview(ReviewCreateViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a valid rating (1-5) and comment.";
            return RedirectToAction(nameof(Details), new { id = model.ProductId });
        }

        var (success, message) = await _reviewService.AddReviewAsync(
            userId, model.ProductId, model.Rating, model.Comment);

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = model.ProductId });
    }
}
