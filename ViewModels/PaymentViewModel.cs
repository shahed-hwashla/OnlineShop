using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace OnlineShop.ViewModels
{
    // Simulated payment. These values are checked and then thrown away - never saved.
    public class PaymentViewModel : IValidatableObject
    {
        public const string SuccessCard = "4242424242424242";
        public const string DeclinedCard = "4000000000000002";

        public Guid CheckoutId { get; set; }

        [Required(ErrorMessage = "Cardholder name is required")]
        [RegularExpression(@"^[\p{L}][\p{L} '\-]{1,59}$", ErrorMessage = "Enter the cardholder name using letters only")]
        public string CardholderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card number is required")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Expiry must look like MM/YY")]
        public string Expiry { get; set; } = string.Empty;

        [Required(ErrorMessage = "Security code is required")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "Security code must be 3 digits")]
        public string SecurityCode { get; set; } = string.Empty;

        public string CardDigits => (CardNumber ?? "").Replace(" ", "").Replace("-", "");

        // Filled by the controller, not by the form
        [ValidateNever]
        public List<CheckoutLine> Lines { get; set; } = new();
        public decimal Total => Lines.Sum(l => l.LineTotal);

        // Extra rules that a simple annotation cannot express
        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (CardDigits != SuccessCard && CardDigits != DeclinedCard)
            {
                yield return new ValidationResult(
                    "Card number is not valid.",
                    new[] { nameof(CardNumber) });
            }

            var month = int.Parse(Expiry[..2]);
            var year = 2000 + int.Parse(Expiry[3..]);
            var firstDayAfterExpiry = new DateTime(year, month, 1).AddMonths(1);

            if (firstDayAfterExpiry <= DateTime.Today)
            {
                yield return new ValidationResult("This card has expired", new[] { nameof(Expiry) });
            }
        }
    }
}
