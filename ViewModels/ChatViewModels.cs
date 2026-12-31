namespace OnlineShop.ViewModels
{
    // JSON that the browser sends
    public class ChatRequest
    {
        public string? Question { get; set; }
    }

    // JSON that the browser sends when the customer presses "Add to cart" in the chat
    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    // JSON that the browser receives. Product data always comes from the database.
    public class ChatResponse
    {
        public string Type { get; set; } = "message";   // recommend, compare, info or message
        public string Message { get; set; } = string.Empty;

        // Only for type "add": how many units the "Add to cart" button adds
        public int Quantity { get; set; } = 1;

        public List<ChatProduct> Products { get; set; } = new();
        public List<ChatSpecRow> Specifications { get; set; } = new();
    }

    public class ChatProduct
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string Price { get; set; } = string.Empty;
        public string? OriginalPrice { get; set; }
        public string Stock { get; set; } = string.Empty;
    }

    // One table row: a specification name and its value for each product
    public class ChatSpecRow
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Values { get; set; } = new();
    }
}
