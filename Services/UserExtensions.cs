using System.Security.Claims;
using OnlineShop.Models;

namespace OnlineShop.Services
{
    public static class UserExtensions
    {
        // The Id of the logged-in user, or null for a guest
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return value == null ? null : int.Parse(value);
        }

        public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Administrator);
    }
}
