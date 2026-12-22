using BookNest.Web.Data;
using BookNest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Services;

public interface IReviewService
{
    Task<bool> CanCustomerReviewAsync(string userId, int productId);
    Task<(bool Success, string Message)> AddReviewAsync(string userId, int productId, int rating, string comment);
    Task<(bool Success, string Message)> ToggleVisibilityAsync(int reviewId);
}

/// <summary>
/// Enforces verified-buyer-only reviews (1 per customer per delivered product) and admin moderation.
/// </summary>
public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;

    public ReviewService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> CanCustomerReviewAsync(string userId, int productId)
    {
        var alreadyReviewed = await _db.Reviews
            .AnyAsync(r => r.UserId == userId && r.ProductId == productId);

        if (alreadyReviewed)
            return false;

        return await _db.Orders
            .AnyAsync(o => o.UserId == userId
                        && o.Status == OrderStatus.Delivered
                        && o.Items.Any(i => i.ProductId == productId));
    }

    public async Task<(bool Success, string Message)> AddReviewAsync(string userId, int productId, int rating, string comment)
    {
        if (rating < 1 || rating > 5)
            return (false, "Rating must be between 1 and 5.");

        if (string.IsNullOrWhiteSpace(comment))
            return (false, "Please enter a review comment.");

        if (!await CanCustomerReviewAsync(userId, productId))
            return (false, "You can only review delivered products you purchased, once per product.");

        _db.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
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
