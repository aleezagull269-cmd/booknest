using System.ComponentModel.DataAnnotations;

namespace BookNest.Web.Models;

/// <summary>
/// Product review and 1-5 rating; open to both registered customers and guest visitors.
/// </summary>
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [MaxLength(100)]
    public string? ReviewerName { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required, MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
