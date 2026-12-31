using OnlineShop.Models;

namespace OnlineShop.ViewModels
{
    // Everything the reviews part of a product page needs
    public class ProductReviews
    {
        public int ProductId { get; set; }
        public int Count { get; set; }
        public double? AverageRating { get; set; }

        // True only for a logged-in customer who bought the product and has not reviewed it yet
        public bool CanReview { get; set; }

        public List<Review> Items { get; set; } = new();
    }
}
