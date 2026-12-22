using BookNest.Web.Data;
using BookNest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Services;

public interface IReviewService
{
    Task<bool> CanCustomerReviewAsync(string? userId, int productId);
    Task<(bool Success, string Message)> AddReviewAsync(string? userId, string? reviewerName, int productId, int rating, string comment);
    Task<(bool Success, string Message)> ToggleVisibilityAsync(int reviewId);
}

/// <summary>
/// Manages product reviews (open to all visitors and customers) and admin moderation.
/// </summary>
public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;

    public ReviewService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> CanCustomerReviewAsync(string? userId, int productId)
    {
        return Task.FromResult(true);
    }

    public async Task<(bool Success, string Message)> AddReviewAsync(
        string? userId,
        string? reviewerName,
        int productId,
        int rating,
        string comment)
    {
        if (rating < 1 || rating > 5)
            return (false, "Rating must be between 1 and 5.");

        if (string.IsNullOrWhiteSpace(comment))
            return (false, "Please enter a review comment.");

        var productExists = await _db.Products.AnyAsync(p => p.Id == productId && p.IsActive);
        if (!productExists)
            return (false, "Product not found.");

        string? displayName = string.IsNullOrWhiteSpace(reviewerName) ? null : reviewerName.Trim();
        if (displayName is null && !string.IsNullOrEmpty(userId))
        {
            displayName = await _db.CustomerProfiles
                .Where(p => p.UserId == userId)
                .Select(p => p.FullName)
                .FirstOrDefaultAsync();
        }

        _db.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            ReviewerName = string.IsNullOrWhiteSpace(displayName) ? "Guest Visitor" : displayName,
            Rating = rating,
            Comment = comment.Trim(),
            IsHidden = false,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, "Thank you for your review!");
    }

    public async Task<(bool Success, string Message)> ToggleVisibilityAsync(int reviewId)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId);
        if (review is null)
            return (false, "Review not found.");

        review.IsHidden = !review.IsHidden;
        await _db.SaveChangesAsync();
        return (true, review.IsHidden ? "Review hidden." : "Review is now visible.");
    }
}
