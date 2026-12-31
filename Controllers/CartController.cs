using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    // Guests can use the cart too. Login is required only at checkout.
    public class CartController : Controller
    {
        private readonly CartService _cart;

        public CartController(CartService cart)
        {
            _cart = cart;
        }

        // Runs before every action: administrators manage the shop, they do not buy
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (User.IsAdmin()) context.Result = Forbid();
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            return View(new CartViewModel { Items = await _cart.GetItemsAsync() });
        }

        [HttpPost]
        public async Task<IActionResult> Add(int productId, int quantity, string? returnUrl)
        {
            ShowResult(await _cart.AddAsync(productId, quantity), "Added to your cart.");
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ChangeQuantity(int productId, int quantity)
        {
            ShowResult(await _cart.ChangeQuantityAsync(productId, quantity), "Quantity updated.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int productId)
        {
            await _cart.RemoveAsync(productId);
            TempData["Success"] = "Removed from your cart.";
            return RedirectToAction("Index");
        }

        private void ShowResult(string? error, string success)
        {
            if (error == null) TempData["Success"] = success;
            else TempData["Error"] = error;
        }
    }
}
