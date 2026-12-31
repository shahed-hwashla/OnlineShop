using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Data;
using OnlineShop.Models;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly ShopDbContext _db;
        private readonly IPasswordHasher<User> _hasher;
        private readonly CartService _cart;

        public AccountController(ShopDbContext db, IPasswordHasher<User> hasher, CartService cart)
        {
            _db = db;
            _hasher = hasher;
            _cart = cart;
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register(string? returnUrl)
        {
            return View(new RegisterViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var email = NormalizeEmail(model.Email);
            if (await _db.Users.AnyAsync(u => u.Email == email))
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered. Try to log in.");
                return View(model);
            }

            // New accounts are always customers
            var user = new User { FullName = model.FullName.Trim(), Email = email, Role = Roles.Customer };
            user.PasswordHash = _hasher.HashPassword(user, model.Password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            await SignInAsync(user);
            TempData["Success"] = $"Welcome, {user.FullName}! Your account is ready.";
            return RedirectAfterLogin(user, model.ReturnUrl);
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var email = NormalizeEmail(model.Email);
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            var passwordIsCorrect = user != null
                && _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) != PasswordVerificationResult.Failed;

            if (!passwordIsCorrect)
            {
                // The same message in both cases, so nobody can learn which emails are registered
                ModelState.AddModelError("", "Wrong email or password.");
                return View(model);
            }

            await SignInAsync(user!);
            return RedirectAfterLogin(user!, model.ReturnUrl);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        // ----- Helpers -----

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        // Creates the encrypted login cookie with the user's id, name and role
        private async Task SignInAsync(User user)
        {
            // A new login starts a new chat
            ChatHistory.Clear(HttpContext.Session);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

            if (user.Role == Roles.Customer)
            {
                await _cart.MoveGuestCartToUserAsync(user.Id);
            }
        }

        private IActionResult RedirectAfterLogin(User user, string? returnUrl)
        {
            // Only addresses inside this site are allowed
            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);

            return user.Role == Roles.Administrator
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Home");
        }
    }
}
