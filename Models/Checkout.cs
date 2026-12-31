namespace OnlineShop.Models
{
    // Created when the checkout page opens. Its Id is the unique checkout identifier.
    public class Checkout
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int UserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Filled only for "Buy Now". Empty means: check out the whole cart.
        public int? BuyNowProductId { get; set; }
        public int BuyNowQuantity { get; set; }

        // What the customer saw on the page (products, quantities and prices).
        // If it changed before payment, the customer must review it again.
        public string Snapshot { get; set; } = string.Empty;
    }
}
