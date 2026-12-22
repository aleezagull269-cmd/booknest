using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Web.Models;

public enum ProductType
{
    Book = 1,
    Stationery = 2
}

/// <summary>
/// Represents a Book or Stationery item sold on BookNest (prices in PKR).
/// </summary>
public class Product
{
    public int Id { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, MaxLength(180)]
    public string Name { get; set; } = string.Empty;

    public ProductType ProductType { get; set; } = ProductType.Book;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Range(0, 1000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(260)]
    public string? ImageFileName { get; set; }

    // Book-specific fields
    [MaxLength(120)]
    public string? Author { get; set; }

    [MaxLength(30)]
    public string? ISBN { get; set; }

    [MaxLength(120)]
    public string? Publisher { get; set; }

    // Stationery-specific field
    [MaxLength(100)]
    public string? Brand { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    [NotMapped]
    public bool IsAvailable => IsActive && StockQuantity > 0;
}
