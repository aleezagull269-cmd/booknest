using BookNest.Web.Data;
using BookNest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Services;

public interface IOrderService
{
    bool IsValidStatusTransition(OrderStatus current, OrderStatus next);
    IReadOnlyList<OrderStatus> GetAllowedNextStatuses(OrderStatus current);
    Task<(bool Success, Order? Order, string Message)> PlaceOrderAsync(string userId, int addressId);
    Task<(bool Success, string Message)> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus);
    Task<(bool Success, string Message)> CancelByCustomerAsync(int orderId, string userId);
}

/// <summary>
/// Handles checkout, transactional stock deduction, status transitions, and one-time stock restoration on cancel.
/// </summary>
public class OrderService : IOrderService
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Processing, OrderStatus.Cancelled],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    private readonly ApplicationDbContext _db;
    private readonly ICartService _cartService;

    public OrderService(ApplicationDbContext db, ICartService cartService)
    {
        _db = db;
        _cartService = cartService;
    }

    public bool IsValidStatusTransition(OrderStatus current, OrderStatus next)
    {
        return AllowedTransitions.TryGetValue(current, out var allowed) && allowed.Contains(next);
    }

    public IReadOnlyList<OrderStatus> GetAllowedNextStatuses(OrderStatus current)
    {
        return AllowedTransitions.TryGetValue(current, out var allowed) ? allowed : [];
    }

    public async Task<(bool Success, Order? Order, string Message)> PlaceOrderAsync(string userId, int addressId)
    {
        // Use EF Core's execution strategy so transactions work safely with EnableRetryOnFailure
        var strategy = _db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync();

            var address = await _db.Addresses
                .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId);

            if (address is null)
                return (false, (Order?)null, "Please select a valid delivery address.");

            var cart = await _db.Carts
                .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart is null || cart.Items.Count == 0)
                return (false, (Order?)null, "Your shopping cart is empty.");

            decimal subtotal = 0m;
            var orderItems = new List<OrderItem>();

            foreach (var cartItem in cart.Items)
            {
                var product = cartItem.Product;
                if (product is null || !product.IsActive)
                {
                    await transaction.RollbackAsync();
                    return (false, (Order?)null, $"'{product?.Name ?? "Item"}' is no longer available.");
                }

                if (cartItem.Quantity <= 0)
                {
                    await transaction.RollbackAsync();
                    return (false, (Order?)null, "Invalid item quantity in cart.");
                }

                if (product.StockQuantity < cartItem.Quantity)
                {
                    await transaction.RollbackAsync();
                    return (false, (Order?)null,
                        $"Insufficient stock for '{product.Name}'. Only {product.StockQuantity} left.");
                }

                // Deduct stock inside the transaction (never negative)
                product.StockQuantity -= cartItem.Quantity;

                subtotal += product.Price * cartItem.Quantity;
                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    UnitPrice = product.Price,
                    Quantity = cartItem.Quantity
                });
            }

            var deliveryCharge = _cartService.CalculateDeliveryCharge(subtotal);
            var totalAmount = subtotal + deliveryCharge;

            var order = new Order
            {
                OrderNumber = GenerateOrderNumber(),
                UserId = userId,
                Status = OrderStatus.Pending,
                Subtotal = subtotal,
                DeliveryCharge = deliveryCharge,
                TotalAmount = totalAmount,
                ShippingRecipientName = address.RecipientName,
                ShippingPhone = address.Phone,
                ShippingStreetAddress = address.StreetAddress,
                ShippingCity = address.City,
                ShippingPostalCode = address.PostalCode,
                StockRestored = false,
                CreatedAt = DateTime.UtcNow,
                Items = orderItems,
                Payment = new Payment
                {
                    Method = PaymentMethod.CashOnDelivery,
                    Status = PaymentStatus.Pending,
                    Amount = totalAmount
                }
            };

            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, order, $"Order {order.OrderNumber} placed successfully!");
        });
    }

    public async Task<(bool Success, string Message)> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus)
    {
        var strategy = _db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync();

            var order = await _db.Orders
                .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order is null)
                return (false, "Order not found.");

            if (!IsValidStatusTransition(order.Status, newStatus))
                return (false, $"Cannot change order status from {order.Status} to {newStatus}.");

            // Restore stock exactly once when transitioning to Cancelled
            if (newStatus == OrderStatus.Cancelled && !order.StockRestored)
            {
                foreach (var item in order.Items)
                {
                    if (item.Product is not null)
                    {
                        item.Product.StockQuantity += item.Quantity;
                    }
                }
                order.StockRestored = true;
            }

            // Mark Cash on Delivery payment as Paid when Delivered
            if (newStatus == OrderStatus.Delivered && order.Payment is not null)
            {
                order.Payment.Status = PaymentStatus.Paid;
                order.Payment.PaidAt = DateTime.UtcNow;
            }

            order.Status = newStatus;
            order.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Order {order.OrderNumber} updated to {newStatus}.");
        });
    }

    public async Task<(bool Success, string Message)> CancelByCustomerAsync(int orderId, string userId)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null)
            return (false, "Order not found.");

        if (order.Status != OrderStatus.Pending)
            return (false, "Only Pending orders can be cancelled.");

        return await UpdateOrderStatusAsync(orderId, OrderStatus.Cancelled);
    }

    private static string GenerateOrderNumber()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"BN-{DateTime.UtcNow:yyyyMMdd}-{suffix}";
    }
}
