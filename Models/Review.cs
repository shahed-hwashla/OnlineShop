namespace OnlineShop.Models
{
    // A review written by a customer who bought the product.
    // A customer can write only one review per product (unique index in ShopDbContext).
    public class Review
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        // 1 to 5 stars (checked in the database too)
        public int Rating { get; set; }

        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
