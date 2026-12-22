using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.Services;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cartService;
    private readonly IOrderService _orderService;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrdersController(
        ApplicationDbContext db,
        ICartService cartService,
        IOrderService orderService,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _cartService = cartService;
        _orderService = orderService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var userId = _userManager.GetUserId(User)!;
        var cart = await _cartService.GetOrCreateCartAsync(userId);

        if (cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty. Add items before checking out.";
            return RedirectToAction("Index", "Products");
        }

        var addresses = await _db.Addresses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .ToListAsync();

        var subtotal = cart.Items
            .Where(i => i.Product is not null)
            .Sum(i => i.Product!.Price * i.Quantity);

        return View(new CheckoutViewModel
        {
            Addresses = addresses,
            SelectedAddressId = addresses.FirstOrDefault(a => a.IsDefault)?.Id ?? addresses.FirstOrDefault()?.Id ?? 0,
            Items = cart.Items.ToList(),
            Subtotal = subtotal,
            DeliveryCharge = _cartService.CalculateDeliveryCharge(subtotal)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;

        if (!ModelState.IsValid || model.SelectedAddressId <= 0)
        {
            TempData["Error"] = "Please select a valid delivery address.";
            return RedirectToAction(nameof(Checkout));
        }

        var (success, order, message) = await _orderService.PlaceOrderAsync(userId, model.SelectedAddressId);
        if (!success || order is null)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(Checkout));
        }

        TempData["Success"] = message;
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var userId = _userManager.GetUserId(User)!;
        var orders = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole(DbInitializer.AdminRole);

        var order = await _db.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && (isAdmin || o.UserId == userId));

        if (order is null)
            return NotFound();

        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var (success, message) = await _orderService.CancelByCustomerAsync(id, userId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
