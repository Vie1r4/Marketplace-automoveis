using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Helpers
{
    public static class UserHelper
    {
        public static string GetUserId(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("Utilizador não autenticado.");
            }
            return userId;
        }

        public static string? GetUserType(ClaimsPrincipal user)
        {
            if (user.IsInRole("Vendedor")) return "Vendedor";
            if (user.IsInRole("Comprador")) return "Comprador";
            if (user.IsInRole("Admin")) return "Admin";
            return null;
        }
    }
}

