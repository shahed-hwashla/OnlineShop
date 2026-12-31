using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    [Authorize(Roles = Roles.Administrator)]
    public class AdminProductController : Controller
    {
        private const string DefaultImage = "/images/products/default.svg";
        private const int MaxStock = 100000;

        private readonly ShopDbContext _db;
        private readonly ImageStorage _images;

        public AdminProductController(ShopDbContext db, ImageStorage images)
        {
            _db = db;
            _images = images;
        }

        // Removed products never appear here again
        private IQueryable<Product> ManagedProducts => _db.Products.Where(p => !p.IsRemoved);

        // GET: /AdminProduct
        public async Task<IActionResult> Index()
        {
            return View(await ManagedProducts
                .Include(p => p.Category)
                .OrderBy(p => p.Category!.Name)
                .ThenBy(p => p.Name)
                .ToListAsync());
        }

        // ----- Add and edit -----

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return await ShowFormAsync(new ProductFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            var product = new Product { ImageUrl = DefaultImage };

            if (!await FillProductAsync(product, model)) return await ShowFormAsync(model);

            product.StockQuantity = model.StockQuantity!.Value;
            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{product.Name} was added to the shop.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await ManagedProducts.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            return await ShowFormAsync(new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Specifications = product.Specifications,
                Price = product.Price,
                CategoryId = product.CategoryId,
                DiscountPrice = product.DiscountPrice,
                DiscountStart = product.DiscountStart?.ToLocalTime(),
                DiscountEnd = product.DiscountEnd?.ToLocalTime(),
                ImageUrl = product.ImageUrl
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            var product = await ManagedProducts.FirstOrDefaultAsync(p => p.Id == model.Id);
            if (product == null) return NotFound();

            model.ImageUrl = product.ImageUrl;
            if (!await FillProductAsync(product, model)) return await ShowFormAsync(model);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"{product.Name} was updated.";
            return RedirectToAction("Index");
        }

        // ----- Stock, hide and remove -----

        // Adds (or subtracts) units in one database command, so it never overwrites a sale made at the same moment
        [HttpPost]
        public async Task<IActionResult> AdjustStock(int id, int change)
        {
            var updatedRows = !ModelState.IsValid || change == 0 || Math.Abs((long)change) > MaxStock
                ? 0
                : await ManagedProducts
                    .Where(p => p.Id == id && p.StockQuantity + change >= 0 && p.StockQuantity + change <= MaxStock)
                    .ExecuteUpdateAsync(p => p.SetProperty(x => x.StockQuantity, x => x.StockQuantity + change));

            if (updatedRows == 0)
                TempData["Error"] = "Stock was not changed. Enter a whole number, and keep the total between 0 and 100,000.";
            else
                TempData["Success"] = $"Stock changed by {change:+#;-#}.";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleHidden(int id)
        {
            var product = await ManagedProducts.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            product.IsHidden = !product.IsHidden;
            await _db.SaveChangesAsync();

            TempData["Success"] = product.IsHidden
                ? $"{product.Name} is hidden from customers."
                : $"{product.Name} is visible to customers again.";
            return RedirectToAction("Index");
        }

        // Marks the product as removed. The row stays, because old orders point to it.
        [HttpPost]
        public async Task<IActionResult> Remove(int id)
        {
            var product = await ManagedProducts.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            product.IsRemoved = true;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{product.Name} was removed. Previous orders were not changed.";
            return RedirectToAction("Index");
        }

        // ----- Helpers -----

        private async Task<IActionResult> ShowFormAsync(ProductFormViewModel model)
        {
            model.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            return View("Form", model);
        }

        // Copies the form into the product. Returns false if something in the form is invalid.
        private async Task<bool> FillProductAsync(Product product, ProductFormViewModel model)
        {
            if (model.CategoryId != null && !await _db.Categories.AnyAsync(c => c.Id == model.CategoryId))
            {
                ModelState.AddModelError(nameof(model.CategoryId), "This category does not exist");
            }

            if (!ModelState.IsValid) return false;

            if (model.Image != null)
            {
                var (url, error) = await _images.SaveAsync(model.Image);
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.Image), error);
                    return false;
                }
                product.ImageUrl = url!;
            }

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Specifications = model.Specifications.Replace("\r", "").Trim();
            product.Price = model.Price!.Value;
            product.CategoryId = model.CategoryId!.Value;
            product.DiscountPrice = model.DiscountPrice;
            product.DiscountStart = model.DiscountStart?.ToUniversalTime();
            product.DiscountEnd = model.DiscountEnd?.ToUniversalTime();

            return true;
        }
    }
}
