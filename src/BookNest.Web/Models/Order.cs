using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Web.Models;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Processing = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}

/// <summary>
/// Customer order with unique order number, status workflow, and delivery address snapshot.
/// </summary>
public class Order
{
    public int Id { get; set; }

    [Required, MaxLength(32)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DeliveryCharge { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    // Snapshot of the delivery address at order placement
    [Required, MaxLength(120)]
    public string ShippingRecipientName { get; set; } = string.Empty;

    [Required, MaxLength(25)]
    public string ShippingPhone { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string ShippingStreetAddress { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string ShippingCity { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? ShippingPostalCode { get; set; }

    /// <summary>
    /// Ensures stock is restored at most once if an order is cancelled.
    /// </summary>
    public bool StockRestored { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}
