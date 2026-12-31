using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;

namespace OnlineShop.Services
{
    // Cancels an order and gives the stock back. Everything runs in one transaction,
    // so the stock comes back exactly once, even with double clicks or parallel requests.
    public class OrderCancelService
    {
        private readonly ShopDbContext _db;

        public OrderCancelService(ShopDbContext db)
        {
            _db = db;
        }

        // Returns an error message, or null when the order was cancelled
        public async Task<string?> CancelAsync(int userId, int orderId)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync();

            // Only an order that is still Pending or Processing changes. A second click finds no row.
            // The database cannot translate our helper method, so the same rule is written out here.
            var changed = await _db.Orders
                .Where(o => o.Id == orderId && o.UserId == userId
                    && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing))
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Cancelled));

            if (changed == 0)
            {
                await transaction.RollbackAsync();
                return await ReasonAsync(userId, orderId);
            }

            await ReturnStockAsync(orderId);
            await transaction.CommitAsync();
            return null;
        }

        // Gives back the quantity of every item of the order
        private async Task ReturnStockAsync(int orderId)
        {
            var items = await _db.OrderItems.Where(i => i.OrderId == orderId).ToListAsync();
            foreach (var item in items)
            {
                var quantity = item.Quantity;
                await _db.Products
                    .Where(p => p.Id == item.ProductId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity));
            }
        }

        // Explains why the order was not cancelled
        private async Task<string> ReasonAsync(int userId, int orderId)
        {
            var status = await _db.Orders
                .Where(o => o.Id == orderId && o.UserId == userId)
                .Select(o => (OrderStatus?)o.Status)
                .FirstOrDefaultAsync();

            if (status == null) return "Order not found.";
            if (status == OrderStatus.Cancelled) return "This order is already cancelled.";
            return "This order can no longer be cancelled.";
        }
    }
}
