using System.ComponentModel.DataAnnotations;
using BookNest.Web.Models;

namespace BookNest.Web.ViewModels;

public class ProductListViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Sort { get; set; }

    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalItems { get; set; }
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Review> VisibleReviews { get; set; } = new();
    public double AverageRating { get; set; }
    public bool CanReview { get; set; }
    public bool HasAlreadyReviewed { get; set; }
    public ReviewCreateViewModel NewReview { get; set; } = new();
}

public class ReviewCreateViewModel
{
    public int ProductId { get; set; }

    [MaxLength(100)]
    [Display(Name = "Your Name")]
    public string? ReviewerName { get; set; }

    [Required, Range(1, 5, ErrorMessage = "Please select a rating from 1 to 5 stars.")]
    public int Rating { get; set; } = 5;

    [Required, MaxLength(1000)]
    [Display(Name = "Your Review")]
    public string Comment { get; set; } = string.Empty;
}
