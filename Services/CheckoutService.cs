using System.Globalization;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.ViewModels;

namespace OnlineShop.Services
{
    public class CheckoutResult
    {
        public Order? Order { get; set; }
        public string? Error { get; set; }

        // True only when this call created the order (not a repeated click), so the email is sent once
        public bool IsNew { get; set; }
    }

    // Everything that happens between "Checkout" and a finished order
    public class CheckoutService
    {
        private readonly ShopDbContext _db;

        public CheckoutService(ShopDbContext db)
        {
            _db = db;
        }

        // Opens a new checkout. productId is filled only for "Buy Now".
        public async Task<Checkout> StartAsync(int userId, int? productId, int quantity)
        {
            var checkout = new Checkout
            {
                UserId = userId,
                BuyNowProductId = productId,
                BuyNowQuantity = productId == null ? 0 : quantity
            };
            checkout.Snapshot = CreateSnapshot(await GetLinesAsync(checkout));

            _db.Checkouts.Add(checkout);
            await _db.SaveChangesAsync();
            return checkout;
        }

        public Task<Checkout?> FindAsync(Guid id, int userId) =>
            _db.Checkouts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        public Task<Order?> FindOrderAsync(Guid checkoutId, int userId) =>
            _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.CheckoutId == checkoutId && o.UserId == userId);

        // The products of this checkout, with current prices from the database
        public async Task<List<CheckoutLine>> GetLinesAsync(Checkout checkout)
        {
            if (checkout.BuyNowProductId != null)
            {
                var product = await _db.Products.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == checkout.BuyNowProductId);

                return product == null
                    ? new List<CheckoutLine>()
                    : new List<CheckoutLine> { new() { Product = product, Quantity = checkout.BuyNowQuantity } };
            }

            return await _db.CartItems.AsNoTracking()
                .Where(i => _db.Carts.Any(c => c.Id == i.CartId && c.UserId == checkout.UserId))
                .OrderBy(i => i.Id)
                .Select(i => new CheckoutLine { Product = i.Product!, Quantity = i.Quantity })
                .ToListAsync();
        }

        // Explains why these products cannot be bought, or returns null when they can
        public static string? FindProblem(List<CheckoutLine> lines)
        {
            if (lines.Count == 0) return "There are no products to check out.";

            foreach (var line in lines)
            {
                if (!line.Product.IsVisible)
                    return $"{line.Product.Name} is no longer sold. Remove it from your cart to continue.";
                if (line.Product.StockQuantity == 0)
                    return $"{line.Product.Name} is out of stock.";
                if (line.Quantity < 1)
                    return "Quantity must be at least 1.";
                if (line.Quantity > line.Product.StockQuantity)
                    return $"Only {line.Product.StockQuantity} of {line.Product.Name} left, but you asked for {line.Quantity}.";
            }

            return null;
        }

        // Pays and creates the order. Either everything is saved, or nothing is.
        public async Task<CheckoutResult> ConfirmAsync(Guid checkoutId, int userId, string cardDigits)
        {
            // The transaction locks the database for writing,
            // so two customers can never buy the last unit at the same moment.
            await using var transaction = await _db.Database.BeginTransactionAsync();

            // 1. The same checkout was already paid (double click / refresh): return the existing order
            var existing = await FindOrderAsync(checkoutId, userId);
            if (existing != null) return new CheckoutResult { Order = existing };

            var checkout = await _db.Checkouts.FirstOrDefaultAsync(c => c.Id == checkoutId && c.UserId == userId);
            if (checkout == null) return Fail("This checkout was not found. Please start again from your cart.");

            // 2. Read current prices and stock, and check that nothing is missing
            var lines = await GetLinesAsync(checkout);
            var problem = FindProblem(lines);
            if (problem != null) return Fail(problem);

            // 3. If something changed since the page was shown, the customer must approve the new total
            var snapshot = CreateSnapshot(lines);
            if (snapshot != checkout.Snapshot)
            {
                checkout.Snapshot = snapshot;
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                return Fail("The products or prices changed. Review the updated total and confirm again. You were not charged.");
            }

            // 4. Reduce stock, only where there is still enough of it
            foreach (var line in lines)
            {
                var updatedRows = await _db.Products
                    .Where(p => p.Id == line.Product.Id && p.StockQuantity >= line.Quantity)
                    .ExecuteUpdateAsync(p => p.SetProperty(x => x.StockQuantity, x => x.StockQuantity - line.Quantity));

                if (updatedRows == 0)
                {
                    await transaction.RollbackAsync();
                    return Fail($"{line.Product.Name} was just sold out. You were not charged.");
                }
            }

            // 5. Simulated payment: one test card always succeeds, the other is always declined
            if (cardDigits != PaymentViewModel.SuccessCard)
            {
                await transaction.RollbackAsync();   // returns the stock
                return Fail("Payment declined by the card issuer. No order was created and you were not charged.");
            }

            // 6. Create the order
            var order = new Order
            {
                CheckoutId = checkoutId,
                UserId = userId,
                Total = lines.Sum(l => l.LineTotal),
                Items = lines.Select(l => new OrderItem
                {
                    ProductId = l.Product.Id,
                    ProductName = l.Product.Name,
                    OriginalPrice = l.Product.Price,
                    UnitPrice = l.Product.CurrentPrice,
                    Quantity = l.Quantity
                }).ToList()
            };
            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            // 7. Empty the cart (Buy Now does not touch the cart)
            if (checkout.BuyNowProductId == null)
            {
                await _db.CartItems
                    .Where(i => _db.Carts.Any(c => c.Id == i.CartId && c.UserId == userId))
                    .ExecuteDeleteAsync();
            }

            await transaction.CommitAsync();
            return new CheckoutResult { Order = order, IsNew = true };
        }

        private static CheckoutResult Fail(string error) => new() { Error = error };

        // Example: "5x1@799.00;8x2@49.00"
        private static string CreateSnapshot(List<CheckoutLine> lines) =>
            string.Join(";", lines.Select(l => string.Create(CultureInfo.InvariantCulture,
                $"{l.Product.Id}x{l.Quantity}@{l.Product.CurrentPrice:F2}")));
    }
}
