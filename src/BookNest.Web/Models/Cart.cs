using System.ComponentModel.DataAnnotations;

namespace BookNest.Web.Models;

/// <summary>
/// Persistent shopping cart owned by a registered user.
/// </summary>
public class Cart
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
