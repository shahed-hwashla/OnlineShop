namespace OnlineShop.Models
{
    // A cart belongs to a logged-in user (UserId) or to a guest (GuestKey, kept in the Session)
    public class Cart
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string? GuestKey { get; set; }

        public List<CartItem> Items { get; set; } = new();
    }

    public class CartItem
    {
        public int Id { get; set; }
        public int CartId { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int Quantity { get; set; }
    }
}
