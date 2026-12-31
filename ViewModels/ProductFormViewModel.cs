using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using OnlineShop.Models;

namespace OnlineShop.ViewModels
{
    // The form the administrator uses to add or edit a product
    public class ProductFormViewModel : IValidatableObject
    {
        public const int MaxDiscountDays = 7;

        public int Id { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 1000 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Add at least one specification")]
        [StringLength(2000)]
        public string Specifications { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required")]
        [Range(0.01, 100000, ErrorMessage = "Price must be between 0.01 and 100,000")]
        public decimal? Price { get; set; }

        // Used only when adding a product. Later changes go through "Adjust stock".
        [Required(ErrorMessage = "Stock quantity is required")]
        [Range(0, 100000, ErrorMessage = "Stock cannot be negative")]
        [Display(Name = "Stock quantity")]
        public int? StockQuantity { get; set; } = 0;

        [Required(ErrorMessage = "Choose a category")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Display(Name = "Discounted price")]
        public decimal? DiscountPrice { get; set; }

        [Display(Name = "Discount starts")]
        public DateTime? DiscountStart { get; set; }

        [Display(Name = "Discount ends")]
        public DateTime? DiscountEnd { get; set; }

        [Display(Name = "Product image")]
        public IFormFile? Image { get; set; }

        // For display only
        [ValidateNever]
        public string ImageUrl { get; set; } = string.Empty;
        [ValidateNever]
        public List<Category> Categories { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            var lines = (Specifications ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines.Any(l => l.Trim() != "" && !System.Text.RegularExpressions.Regex.IsMatch(l, @"^\s*[^:\s][^:]*:\s*\S")))
            {
                yield return new ValidationResult(
                    "Write each specification on its own line as \"Name: value\", for example \"RAM: 16 GB\"",
                    new[] { nameof(Specifications) });
            }

            // No discount at all is fine
            if (DiscountPrice == null && DiscountStart == null && DiscountEnd == null)
            {
                yield break;
            }

            if (DiscountPrice == null || DiscountStart == null || DiscountEnd == null)
            {
                yield return new ValidationResult(
                    "For a discount, fill in the price, the start date and the end date",
                    new[] { nameof(DiscountPrice) });
                yield break;
            }

            if (DiscountPrice < 0.01m || DiscountPrice >= Price)
            {
                yield return new ValidationResult(
                    "The discounted price must be above zero and lower than the regular price",
                    new[] { nameof(DiscountPrice) });
            }

            if (DiscountEnd <= DiscountStart)
            {
                yield return new ValidationResult(
                    "The discount must end after it starts", new[] { nameof(DiscountEnd) });
            }
            else if (DiscountEnd - DiscountStart > TimeSpan.FromDays(MaxDiscountDays))
            {
                yield return new ValidationResult(
                    $"A discount can last at most {MaxDiscountDays} days", new[] { nameof(DiscountEnd) });
            }
        }
    }
}
