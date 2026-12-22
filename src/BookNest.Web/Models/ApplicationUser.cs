using Microsoft.AspNetCore.Identity;

namespace BookNest.Web.Models;

/// <summary>
/// Custom Identity user for BookNest customers and administrators.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public CustomerProfile? Profile { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public Cart? Cart { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
