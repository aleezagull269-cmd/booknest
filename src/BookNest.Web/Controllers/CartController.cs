using BookNest.Web.Models;
using BookNest.Web.Services;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Web.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ICartService _cartService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CartController(ICartService cartService, UserManager<ApplicationUser> userManager)
    {
        _cartService = cartService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var cart = await _cartService.GetOrCreateCartAsync(userId);

        var subtotal = cart.Items
            .Where(i => i.Product is not null)
            .Sum(i => i.Product!.Price * i.Quantity);

        var hasStockIssues = cart.Items.Any(i =>
            i.Product is null || !i.Product.IsActive || i.Product.StockQuantity < i.Quantity);

        return View(new CartViewModel
        {
            Items = cart.Items.ToList(),
            Subtotal = subtotal,
            DeliveryCharge = _cartService.CalculateDeliveryCharge(subtotal),
            HasStockIssues = hasStockIssues
        });
    }

    [HttpPost]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var userId = _userManager.GetUserId(User)!;
        var (success, message) = await _cartService.AddToCartAsync(userId, productId, quantity);
        TempData[success ? "Success" : "Error"] = message;

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
    {
        var userId = _userManager.GetUserId(User)!;
        var (success, message) = await _cartService.UpdateQuantityAsync(userId, cartItemId, quantity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var userId = _userManager.GetUserId(User)!;
        var (success, message) = await _cartService.RemoveItemAsync(userId, cartItemId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}
