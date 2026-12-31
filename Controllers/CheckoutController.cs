using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineShop.Models;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    [Authorize(Roles = Roles.Customer)]
    public class CheckoutController : Controller
    {
        private readonly CheckoutService _checkout;
        private readonly EmailService _email;

        public CheckoutController(CheckoutService checkout, EmailService email)
        {
            _checkout = checkout;
            _email = email;
        }

        private int UserId => User.GetUserId()!.Value;

        // GET: /Checkout                          -> the whole cart
        // GET: /Checkout?productId=5&quantity=1   -> Buy Now
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index(int? productId, int quantity = 1)
        {
            var checkout = await _checkout.StartAsync(UserId, productId, quantity);
            var lines = await _checkout.GetLinesAsync(checkout);

            var problem = CheckoutService.FindProblem(lines);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return productId != null && lines.Count > 0 && lines[0].Product.IsVisible
                    ? RedirectToAction("Details", "Product", new { id = productId })
                    : RedirectToAction("Index", "Cart");
            }

            return View(new PaymentViewModel { CheckoutId = checkout.Id, Lines = lines });
        }

        // POST: /Checkout/Confirm
        [HttpPost]
        public async Task<IActionResult> Confirm(PaymentViewModel model)
        {
            // Already paid? Show the same order again instead of creating a new one
            var existing = await _checkout.FindOrderAsync(model.CheckoutId, UserId);
            if (existing != null) return ShowOrder(existing);

            if (ModelState.IsValid)
            {
                var result = await _checkout.ConfirmAsync(model.CheckoutId, UserId, model.CardDigits);
                if (result.Order != null)
                {
                    // The order is already saved, so the email cannot break it
                    if (result.IsNew) await _email.OrderPlacedAsync(result.Order.Id);
                    return ShowOrder(result.Order);
                }

                ModelState.AddModelError("", result.Error!);
            }

            // Something is wrong: show the page again with current prices
            var checkout = await _checkout.FindAsync(model.CheckoutId, UserId);
            if (checkout == null)
            {
                TempData["Error"] = "This checkout was not found. Please start again from your cart.";
                return RedirectToAction("Index", "Cart");
            }

            model.Lines = await _checkout.GetLinesAsync(checkout);
            return View("Index", model);
        }

        // Redirect after POST: refreshing the next page does not send the payment again
        private IActionResult ShowOrder(Order order)
        {
            TempData["Success"] = "Payment approved. Thank you for your order!";
            return RedirectToAction("Details", "Order", new { id = order.Id });
        }
    }
}
