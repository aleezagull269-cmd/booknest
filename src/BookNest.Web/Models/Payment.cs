using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Web.Models;

public enum PaymentMethod
{
    CashOnDelivery = 1
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2
}

/// <summary>
/// Payment record for an order. BookNest uses Cash on Delivery only (no card details stored).
/// </summary>
public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.CashOnDelivery;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public DateTime? PaidAt { get; set; }
}
