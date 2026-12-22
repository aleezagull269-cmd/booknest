using System.ComponentModel.DataAnnotations;

namespace BookNest.Web.Models;

/// <summary>
/// Delivery address saved by a customer. Orders copy these fields so edits don't alter past orders.
/// </summary>
public class Address
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, MaxLength(40)]
    public string Label { get; set; } = "Home";

    [Required, MaxLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [Required, MaxLength(25)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string StreetAddress { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string City { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    public bool IsDefault { get; set; }
}
