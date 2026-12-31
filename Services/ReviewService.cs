using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.ViewModels;

namespace OnlineShop.Services
{
    // Reviews. Only a customer who bought the product (in an order that was not cancelled) can review it.
    public class ReviewService
    {
        private const int MaxTextLength = 500;

        private readonly ShopDbContext _db;

        public ReviewService(ShopDbContext db)
        {
            _db = db;
        }

        // Returns an error message, or null when the review is saved
        public async Task<string?> AddAsync(int userId, int productId, int rating, string? text)
        {
            var body = (text ?? "").Trim();

            if (rating < 1 || rating > 5) return "Choose a rating from 1 to 5.";
            if (body.Length < 2 || body.Length > MaxTextLength) return "Write a short review of 2 to 500 characters.";
            if (!await HasBoughtAsync(userId, productId)) return "Only customers who bought this product can review it.";
            if (await _db.Reviews.AnyAsync(r => r.UserId == userId && r.ProductId == productId))
            {
                return "You have already reviewed this product.";
            }

            _db.Reviews.Add(new Review { ProductId = productId, UserId = userId, Rating = rating, Text = body });

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A double click: the unique index refused the second review
                return "You have already reviewed this product.";
            }

            return null;
        }

        // The reviews and the average of one product, for the product page
        public async Task<ProductReviews> GetAsync(int productId, int? userId)
        {
            var items = await _db.Reviews.AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.ProductId == productId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var canReview = userId != null
                && !items.Any(r => r.UserId == userId)
                && await HasBoughtAsync(userId.Value, productId);

            return new ProductReviews
            {
                ProductId = productId,
                Count = items.Count,
                AverageRating = items.Count == 0 ? null : items.Average(r => r.Rating),
                CanReview = canReview,
                Items = items
            };
        }

        // An order of this customer with this product that was not cancelled
        private Task<bool> HasBoughtAsync(int userId, int productId) =>
            _db.Orders.AnyAsync(o => o.UserId == userId
                && o.Status != OrderStatus.Cancelled
                && o.Items.Any(i => i.ProductId == productId));
    }
}
