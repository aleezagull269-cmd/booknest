using BookNest.Web.Data;
using BookNest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Services;

public interface ICartService
{
    decimal CalculateDeliveryCharge(decimal subtotal);
    Task<Cart> GetOrCreateCartAsync(string userId);
    Task<int> GetCartItemCountAsync(string userId);
    Task<(bool Success, string Message)> AddToCartAsync(string userId, int productId, int quantity);
    Task<(bool Success, string Message)> UpdateQuantityAsync(string userId, int cartItemId, int quantity);
    Task<(bool Success, string Message)> RemoveItemAsync(string userId, int cartItemId);
    Task ClearCartAsync(string userId);
}

/// <summary>
/// Manages persistent shopping carts, stock checks, and PKR delivery fee calculation.
/// </summary>
public class CartService : ICartService
{
    public const decimal StandardDeliveryCharge = 200m;
    public const decimal FreeDeliveryThreshold = 3000m;

    private readonly ApplicationDbContext _db;

    public CartService(ApplicationDbContext db)
    {
        _db = db;
    }

    public decimal CalculateDeliveryCharge(decimal subtotal)
    {
        if (subtotal <= 0m || subtotal >= FreeDeliveryThreshold)
            return 0m;

        return StandardDeliveryCharge;
    }

    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is not null)
            return cart;

        cart = new Cart { UserId = userId };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public async Task<int> GetCartItemCountAsync(string userId)
    {
        return await _db.CartItems
            .Where(ci => ci.Cart != null && ci.Cart.UserId == userId)
            .SumAsync(ci => (int?)ci.Quantity) ?? 0;
    }

    public async Task<(bool Success, string Message)> AddToCartAsync(string userId, int productId, int quantity)
    {
        if (quantity <= 0)
            return (false, "Quantity must be at least 1.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null || !product.IsActive)
            return (false, "This product is currently unavailable.");

        if (product.StockQuantity <= 0)
            return (false, "This product is out of stock.");

        var cart = await GetOrCreateCartAsync(userId);
        var existing = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var desiredQuantity = (existing?.Quantity ?? 0) + quantity;

        if (desiredQuantity > product.StockQuantity)
            return (false, $"Only {product.StockQuantity} unit(s) of '{product.Name}' are available in stock.");

        if (existing is null)
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            existing.Quantity = desiredQuantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, $"Added '{product.Name}' to your cart.");
    }

    public async Task<(bool Success, string Message)> UpdateQuantityAsync(string userId, int cartItemId, int quantity)
    {
        var item = await _db.CartItems
            .Include(ci => ci.Cart)
            .Include(ci => ci.Product)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart != null && ci.Cart.UserId == userId);

        if (item is null)
            return (false, "Cart item not found.");

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
            item.Cart!.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return (true, "Item removed from cart.");
        }

        if (item.Product is null || !item.Product.IsActive)
            return (false, "Product is no longer available.");

        if (quantity > item.Product.StockQuantity)
            return (false, $"Only {item.Product.StockQuantity} unit(s) available in stock.");

        item.Quantity = quantity;
        item.Cart!.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Cart updated.");
    }

    public async Task<(bool Success, string Message)> RemoveItemAsync(string userId, int cartItemId)
    {
        var item = await _db.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart != null && ci.Cart.UserId == userId);

        if (item is null)
            return (false, "Cart item not found.");

        _db.CartItems.Remove(item);
        if (item.Cart is not null)
            item.Cart.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (true, "Item removed from cart.");
    }

    public async Task ClearCartAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is not null && cart.Items.Count > 0)
        {
            _db.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }
}
