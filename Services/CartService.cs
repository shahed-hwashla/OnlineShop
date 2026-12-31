using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;

namespace OnlineShop.Services
{
    // Finds the current cart (user or guest) and changes its content
    public class CartService
    {
        private const string GuestKeyName = "GuestCartKey";

        private readonly ShopDbContext _db;
        private readonly IHttpContextAccessor _http;

        public CartService(ShopDbContext db, IHttpContextAccessor http)
        {
            _db = db;
            _http = http;
        }

        private HttpContext Context => _http.HttpContext!;

        public async Task<List<CartItem>> GetItemsAsync()
        {
            var cart = await FindCartAsync();
            if (cart == null) return new List<CartItem>();

            return await _db.CartItems
                .AsNoTracking()
                .Include(i => i.Product)
                .Where(i => i.CartId == cart.Id)
                .OrderBy(i => i.Id)
                .ToListAsync();
        }

        public async Task<int> CountAsync()
        {
            var cart = await FindCartAsync();
            return cart == null ? 0 : await _db.CartItems.Where(i => i.CartId == cart.Id).SumAsync(i => i.Quantity);
        }

        // Returns an error message, or null when everything is fine
        public async Task<string?> AddAsync(int productId, int quantity)
        {
            var cart = await FindCartAsync();
            var existing = cart == null
                ? null
                : await _db.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductId == productId);

            var newQuantity = (long)quantity + (existing?.Quantity ?? 0);
            var error = quantity < 1
                ? "Quantity must be at least 1."
                : await CheckQuantityAsync(productId, newQuantity);
            if (error != null) return error;

            if (existing != null)
            {
                existing.Quantity = (int)newQuantity;
            }
            else
            {
                cart ??= await CreateCartAsync();
                _db.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = productId, Quantity = quantity });
            }

            await _db.SaveChangesAsync();
            return null;
        }

        public async Task<string?> ChangeQuantityAsync(int productId, int quantity)
        {
            var item = await FindItemAsync(productId);
            if (item == null) return "This product is not in your cart.";
            if (quantity < 1) return "Quantity must be at least 1. To delete the product, use Remove.";

            var error = await CheckQuantityAsync(productId, quantity);
            if (error != null) return error;

            item.Quantity = quantity;
            await _db.SaveChangesAsync();
            return null;
        }

        public async Task RemoveAsync(int productId)
        {
            var item = await FindItemAsync(productId);
            if (item == null) return;

            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
        }

        // After login: move the products from the guest cart to the user's cart
        public async Task MoveGuestCartToUserAsync(int userId)
        {
            var key = Context.Session.GetString(GuestKeyName);
            if (key == null) return;

            var guestCart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.GuestKey == key);
            Context.Session.Remove(GuestKeyName);
            if (guestCart == null) return;

            var userCart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
            if (userCart == null)
            {
                guestCart.UserId = userId;
                guestCart.GuestKey = null;
            }
            else
            {
                foreach (var guestItem in guestCart.Items)
                {
                    var userItem = userCart.Items.FirstOrDefault(i => i.ProductId == guestItem.ProductId);
                    if (userItem == null)
                    {
                        userCart.Items.Add(new CartItem { ProductId = guestItem.ProductId, Quantity = guestItem.Quantity });
                    }
                    else
                    {
                        userItem.Quantity = Math.Max(userItem.Quantity, guestItem.Quantity);
                    }
                }
                _db.Carts.Remove(guestCart);
            }

            await _db.SaveChangesAsync();
        }

        // ----- Helpers -----

        private async Task<string?> CheckQuantityAsync(int productId, long quantity)
        {
            var product = await _db.VisibleProducts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null) return "This product is no longer available.";
            if (product.StockQuantity == 0) return $"{product.Name} is out of stock.";
            if (quantity > product.StockQuantity)
            {
                return $"Only {product.StockQuantity} of {product.Name} in stock. You asked for {quantity} in total.";
            }

            return null;
        }

        private async Task<Cart?> FindCartAsync()
        {
            var userId = Context.User.GetUserId();
            if (userId != null)
            {
                return await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            }

            var key = Context.Session.GetString(GuestKeyName);
            return key == null ? null : await _db.Carts.FirstOrDefaultAsync(c => c.GuestKey == key);
        }

        private async Task<CartItem?> FindItemAsync(int productId)
        {
            var cart = await FindCartAsync();
            return cart == null
                ? null
                : await _db.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductId == productId);
        }

        private async Task<Cart> CreateCartAsync()
        {
            var cart = new Cart { UserId = Context.User.GetUserId() };

            if (cart.UserId == null)
            {
                cart.GuestKey = Guid.NewGuid().ToString();
                Context.Session.SetString(GuestKeyName, cart.GuestKey);
            }

            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
            return cart;
        }
    }
}
