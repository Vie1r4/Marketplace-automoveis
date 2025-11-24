using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Helpers
{
    /// <summary>
    /// Helper para obter informações do utilizador do Identity
    /// </summary>
    public static class UserHelper
    {
        /// <summary>
        /// Obtém o ID do utilizador (string do Identity)
        /// </summary>
        public static string GetUserId(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("Utilizador não autenticado.");
            }
            return userId;
        }

        /// <summary>
        /// Obtém o tipo de utilizador (Role)
        /// </summary>
        public static string? GetUserType(ClaimsPrincipal user)
        {
            if (user.IsInRole("Vendedor")) return "Vendedor";
            if (user.IsInRole("Comprador")) return "Comprador";
            if (user.IsInRole("Admin")) return "Admin";
            return null;
        }
    }
}

