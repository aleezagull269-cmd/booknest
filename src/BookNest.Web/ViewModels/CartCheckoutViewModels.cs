using System.ComponentModel.DataAnnotations;
using BookNest.Web.Models;

namespace BookNest.Web.ViewModels;

public class CartViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal Total => Subtotal + DeliveryCharge;
    public bool HasStockIssues { get; set; }
}

public class CheckoutViewModel
{
    public List<Address> Addresses { get; set; } = new();

    [Required(ErrorMessage = "Please select a delivery address.")]
    [Display(Name = "Delivery Address")]
    public int SelectedAddressId { get; set; }

    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal Total => Subtotal + DeliveryCharge;
}
