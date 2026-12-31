using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    // Overview, categories, customers and orders. Products are in AdminProductController.
    [Authorize(Roles = Roles.Administrator)]
    public class AdminController : Controller
    {
        private const int MinCategories = 4;
        private const int LowStockLimit = 3;

        private readonly ShopDbContext _db;
        private readonly AiFailureSwitch _aiFailure;
        private readonly EmailService _email;

        public AdminController(ShopDbContext db, AiFailureSwitch aiFailure, EmailService email)
        {
            _db = db;
            _email = email;
            _aiFailure = aiFailure;
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            return View(new AdminHomeViewModel
            {
                ProductCount = await _db.VisibleProducts.CountAsync(),
                CustomerCount = await _db.Users.CountAsync(u => u.Role == Roles.Customer),
                OpenOrderCount = await _db.Orders.CountAsync(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled),
                LowStock = await _db.VisibleProducts
                    .Where(p => p.StockQuantity <= LowStockLimit)
                    .OrderBy(p => p.StockQuantity)
                    .ToListAsync(),
                RecentOrders = await _db.Orders
                    .Include(o => o.User)
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                AiFailureIsOn = _aiFailure.IsOn
            });
        }

        // For the project defense: shows that the shop works while the AI API is down
        [HttpPost]
        public IActionResult ToggleAiFailure()
        {
            _aiFailure.IsOn = !_aiFailure.IsOn;
            return RedirectToAction("Index");
        }

        // ----- Categories -----

        public async Task<IActionResult> Categories()
        {
            return View(await _db.Categories
                .Include(c => c.Products.Where(p => !p.IsRemoved))
                .OrderBy(c => c.Name)
                .ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> SaveCategory([Bind("Id,Name")] Category model)
        {
            model.Name = (model.Name ?? "").Trim();
            var lowerName = model.Name.ToLower();

            if (!ModelState.IsValid)
            {
                return CategoryError(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
            }

            if (await _db.Categories.AnyAsync(c => c.Id != model.Id && c.Name.ToLower() == lowerName))
            {
                return CategoryError($"The category \"{model.Name}\" already exists.");
            }

            if (model.Id == 0)
            {
                _db.Categories.Add(new Category { Name = model.Name });
            }
            else
            {
                var category = await _db.Categories.FindAsync(model.Id);
                if (category == null) return NotFound();
                category.Name = model.Name;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Category \"{model.Name}\" saved.";
            return RedirectToAction("Categories");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();

            if (await _db.Categories.CountAsync() <= MinCategories)
                return CategoryError($"The shop must have at least {MinCategories} categories.");

            // Removed products still belong to old orders, so they count too
            if (await _db.Products.AnyAsync(p => p.CategoryId == id))
                return CategoryError($"\"{category.Name}\" still has products, or products that appear in old orders.");

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Category \"{category.Name}\" deleted.";
            return RedirectToAction("Categories");
        }

        private IActionResult CategoryError(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction("Categories");
        }

        // ----- Customers -----

        public async Task<IActionResult> Customers()
        {
            return View(await _db.Users
                .Where(u => u.Role == Roles.Customer)
                .OrderBy(u => u.FullName)
                .Select(u => new CustomerRow
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    CreatedAt = u.CreatedAt,
                    OrderCount = u.Orders.Count
                })
                .ToListAsync());
        }

        public async Task<IActionResult> Customer(int id)
        {
            var customer = await _db.Users
                .Include(u => u.Orders.OrderByDescending(o => o.CreatedAt))
                .ThenInclude(o => o.Items)
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Customer);

            return customer == null ? NotFound() : View(customer);
        }

        // ----- Orders -----

        public async Task<IActionResult> Orders(OrderStatus? status)
        {
            ViewBag.Status = status;

            return View(await _db.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .Where(o => status == null || o.Status == status)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync());
        }

        public async Task<IActionResult> Order(int id)
        {
            var order = await _db.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            return order == null ? NotFound() : View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus? status)
        {
            if (status == null || !OrderStatusRules.AdminChoices.Contains(status.Value))
            {
                TempData["Error"] = "Choose one of the statuses in the list.";
                return RedirectToAction("Order", new { id });
            }

            // The update skips cancelled orders, so a customer's cancellation cannot be reopened
            var changed = await _db.Orders
                .Where(o => o.Id == id && o.Status != OrderStatus.Cancelled)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status.Value));

            if (changed == 0)
            {
                if (!await _db.Orders.AnyAsync(o => o.Id == id)) return NotFound();
                TempData["Error"] = "The customer cancelled this order, so its status cannot be changed.";
            }
            else
            {
                await _email.StatusChangedAsync(id);   // after the change is saved
                TempData["Success"] = $"Order #{id} is now {status}.";
            }

            return RedirectToAction("Order", new { id });
        }
    }
}
