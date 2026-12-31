using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ShopDbContext _db;

        public HomeController(ShopDbContext db)
        {
            _db = db;
        }

        // GET: /
        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;

            var model = new HomeViewModel
            {
                ProductCount = await _db.VisibleProducts.CountAsync(),
                Categories = await _db.Categories.OrderBy(c => c.Id).ToListAsync(),

                Popular = await _db.VisibleProducts
                    .OrderByDescending(p => _db.CountedOrderItems.Where(i => i.ProductId == p.Id).Sum(i => i.Quantity))
                    .ThenBy(p => p.Name)
                    .Take(4)
                    .ToListAsync(),

                Discounted = await _db.VisibleProducts
                    .Where(p => p.DiscountPrice != null && p.DiscountStart <= now && p.DiscountEnd > now)
                    .OrderBy(p => p.DiscountEnd)
                    .Take(4)
                    .ToListAsync()
            };

            return View(model);
        }

        // Shown for errors such as 404 (page not found) or 400 (bad request)
        [IgnoreAntiforgeryToken]
        public IActionResult Status(int id)
        {
            return View(id);
        }

        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
