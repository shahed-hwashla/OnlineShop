using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.Services;

namespace OnlineShop.Controllers
{
    [Authorize(Roles = Roles.Customer)]
    public class OrderController : Controller
    {
        private readonly ShopDbContext _db;
        private readonly OrderCancelService _cancel;
        private readonly EmailService _email;

        public OrderController(ShopDbContext db, OrderCancelService cancel, EmailService email)
        {
            _db = db;
            _cancel = cancel;
            _email = email;
        }

        // Only the orders of the logged-in customer. Every action starts from here.
        private IQueryable<Order> MyOrders
        {
            get
            {
                var userId = User.GetUserId();
                return _db.Orders.Include(o => o.Items).Where(o => o.UserId == userId);
            }
        }

        // GET: /Order
        public async Task<IActionResult> Index()
        {
            return View(await MyOrders.OrderByDescending(o => o.CreatedAt).ToListAsync());
        }

        // GET: /Order/Details/5 - returns 404 for an order of another customer
        public async Task<IActionResult> Details(int id)
        {
            var order = await MyOrders.FirstOrDefaultAsync(o => o.Id == id);
            return order == null ? NotFound() : View(order);
        }

        // POST: /Order/Cancel/5 (the page asks the customer to confirm first)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.GetUserId();
            if (userId == null) return Challenge();

            var error = await _cancel.CancelAsync(userId.Value, id);
            if (error == null)
            {
                await _email.CancelledAsync(id);   // after the cancellation is saved
                TempData["Success"] = "Your order was cancelled and the products are back in stock.";
            }
            else
            {
                TempData["Error"] = error;
            }

            // Another customer's order gives 404 here, the same as the Details page
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
