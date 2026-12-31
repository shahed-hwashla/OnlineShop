using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    public class ProductController : Controller
    {
        private readonly ShopDbContext _db;
        private readonly ReviewService _reviews;

        public ProductController(ShopDbContext db, ReviewService reviews)
        {
            _db = db;
            _reviews = reviews;
        }

        // GET: /Product?search=laptop&maxPrice=800&sort=price_asc
        public async Task<IActionResult> Index(CatalogViewModel model)
        {
            if (model.MinPrice < 0 || model.MaxPrice < 0)
            {
                ModelState.AddModelError("", "Prices cannot be negative.");
            }
            else if (model.MinPrice > model.MaxPrice)
            {
                ModelState.AddModelError("", "The minimum price is higher than the maximum price.");
            }

            model.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

            if (ModelState.IsValid)
            {
                var products = Filter(_db.VisibleProducts.Include(p => p.Category), model);
                model.Products = await Sort(products, model.Sort).ToListAsync();
            }

            return View(model);
        }

        // GET: /Product/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _db.VisibleProducts
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            // Average, count and reviews for the product page
            ViewBag.Reviews = await _reviews.GetAsync(id, User.GetUserId());
            return View(product);
        }

        // POST: /Product/Review (only customers; the form sends the CSRF token)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Customer)]
        public async Task<IActionResult> Review(int productId, int rating, string? text)
        {
            var userId = User.GetUserId();
            if (userId == null) return Challenge();

            var error = await _reviews.AddAsync(userId.Value, productId, rating, text);
            if (error == null)
            {
                TempData["Success"] = "Thank you for your review!";
            }
            else
            {
                TempData["Error"] = error;
            }

            return RedirectToAction(nameof(Details), new { id = productId });
        }

        // ----- Helpers -----

        private static IQueryable<Product> Filter(IQueryable<Product> products, CatalogViewModel model)
        {
            var now = DateTime.UtcNow;

            // Every word must appear in the name, category, description or specifications
            var words = (model.Search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(8);
            foreach (var word in words)
            {
                // % and _ have a special meaning in LIKE, so they are escaped
                var pattern = "%" + word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

                products = products.Where(p =>
                    EF.Functions.Like(p.Name, pattern, "\\")
                    || EF.Functions.Like(p.Category!.Name, pattern, "\\")
                    || EF.Functions.Like(p.Description, pattern, "\\")
                    || EF.Functions.Like(p.Specifications, pattern, "\\"));
            }

            if (model.CategoryId != null)
            {
                products = products.Where(p => p.CategoryId == model.CategoryId);
            }

            // Price filters use the price the customer really pays (after discount)
            if (model.MinPrice != null)
            {
                products = products.Where(p =>
                    (p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now ? p.DiscountPrice.Value : p.Price) >= model.MinPrice);
            }

            if (model.MaxPrice != null)
            {
                products = products.Where(p =>
                    (p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now ? p.DiscountPrice.Value : p.Price) <= model.MaxPrice);
            }

            if (model.InStockOnly)
            {
                products = products.Where(p => p.StockQuantity > 0);
            }

            if (model.DiscountedOnly)
            {
                products = products.Where(p => p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now);
            }

            return products;
        }

        private IQueryable<Product> Sort(IQueryable<Product> products, string sort)
        {
            var now = DateTime.UtcNow;

            return sort switch
            {
                "price_asc" => products
                    .OrderBy(p => p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now ? p.DiscountPrice.Value : p.Price)
                    .ThenBy(p => p.Name),

                "price_desc" => products
                    .OrderByDescending(p => p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now ? p.DiscountPrice.Value : p.Price)
                    .ThenBy(p => p.Name),

                // Popularity = total quantity sold. Orders exist only after a successful payment.
                _ => products
                    .OrderByDescending(p => _db.CountedOrderItems.Where(i => i.ProductId == p.Id).Sum(i => i.Quantity))
                    .ThenBy(p => p.Name)
            };
        }
    }
}
