using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineShop.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;

        // One specification per line, for example "RAM: 16 GB"
        public string Specifications { get; set; } = string.Empty;

        public decimal Price { get; set; }
        public int StockQuantity { get; set; }

        // Discount: all three fields are filled, or all three are empty
        public decimal? DiscountPrice { get; set; }
        public DateTime? DiscountStart { get; set; }
        public DateTime? DiscountEnd { get; set; }

        // Hidden = can be shown again. Removed = deleted for good,
        // but the row stays in the database so that old orders keep working.
        public bool IsHidden { get; set; }
        public bool IsRemoved { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // ----- Calculated values (not saved in the database) -----

        [NotMapped]
        public bool IsDiscountActive =>
            DiscountPrice.HasValue
            && DiscountStart <= DateTime.UtcNow
            && DiscountEnd > DateTime.UtcNow;

        [NotMapped]
        public decimal CurrentPrice => IsDiscountActive ? DiscountPrice!.Value : Price;

        [NotMapped]
        public bool IsVisible => !IsHidden && !IsRemoved;

        [NotMapped]
        public bool CanBePurchased => IsVisible && StockQuantity > 0;

        // Turns the specifications text into (name, value) pairs
        public List<(string Name, string Value)> GetSpecifications()
        {
            var result = new List<(string Name, string Value)>();

            foreach (var line in Specifications.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split(':', 2);
                if (parts.Length == 2 && parts[0].Trim() != "" && parts[1].Trim() != "")
                {
                    result.Add((parts[0].Trim(), parts[1].Trim()));
                }
            }

            return result;
        }
    }
}
