using OnlineShop.Models;

namespace OnlineShop.ViewModels
{
    // Search form + results for the catalog page
    public class CatalogViewModel
    {
        // Values the customer typed (filled automatically from the URL)
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool InStockOnly { get; set; }
        public bool DiscountedOnly { get; set; }
        public string Sort { get; set; } = "popular";

        // Filled by the controller
        public List<Category> Categories { get; set; } = new();
        public List<Product> Products { get; set; } = new();
    }

    public class HomeViewModel
    {
        public int ProductCount { get; set; }
        public List<Category> Categories { get; set; } = new();
        public List<Product> Popular { get; set; } = new();
        public List<Product> Discounted { get; set; } = new();
    }

    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();

        public decimal Total => Items.Sum(i => i.Product!.CurrentPrice * i.Quantity);
        public decimal Saved => Items.Sum(i => (i.Product!.Price - i.Product.CurrentPrice) * i.Quantity);
        public bool HasProblem => Items.Any(i => !i.Product!.IsVisible || i.Product.StockQuantity < i.Quantity);
    }

    // One product row in the checkout page
    public class CheckoutLine
    {
        public Product Product { get; set; } = new();
        public int Quantity { get; set; }
        public decimal LineTotal => Product.CurrentPrice * Quantity;
    }
}
