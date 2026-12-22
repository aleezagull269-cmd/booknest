using System.ComponentModel.DataAnnotations;

namespace BookNest.Web.Models;

/// <summary>
/// Stores extended profile details for a registered user.
/// </summary>
public class CustomerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(25)]
    public string? Phone { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
