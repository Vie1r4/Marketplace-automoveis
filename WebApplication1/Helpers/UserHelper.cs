using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WebApplication1.Models;
using WebApplication1.Data;

namespace WebApplication1.Helpers
{
    /// <summary>
    /// Helper para obter informações do utilizador de forma compatível
    /// entre o sistema antigo (Claims) e novo (Identity)
    /// </summary>
    public static class UserHelper
    {
        /// <summary>
        /// Obtém o ID do utilizador (compatível com sistema antigo e novo)
        /// </summary>
        public static string? GetUserId(ClaimsPrincipal user)
        {
            // Tentar obter do Identity (string)
            var identityId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(identityId))
            {
                return identityId;
            }

            // Fallback para sistema antigo (int convertido para string)
            var oldId = user.FindFirstValue("AuthId");
            return oldId;
        }

        /// <summary>
        /// Obtém o ID do utilizador como int (para compatibilidade com tabelas antigas)
        /// </summary>
        public static int? GetUserIdAsInt(ClaimsPrincipal user, ApplicationDbContext? identityContext = null)
        {
            var userId = GetUserId(user);
            if (string.IsNullOrEmpty(userId))
                return null;

            // Se for string (Identity), tentar mapear para int através da tabela Autenticado
            // ou criar mapeamento
            if (int.TryParse(userId, out var intId))
            {
                return intId;
            }

            // Se for string do Identity, precisamos mapear
            // Por agora retornamos null e o código terá de lidar com isso
            return null;
        }

        /// <summary>
        /// Obtém o tipo de utilizador (Role ou Claim)
        /// </summary>
        public static string? GetUserType(ClaimsPrincipal user)
        {
            // Tentar obter do Role (Identity)
            if (user.IsInRole("Vendedor")) return "Vendedor";
            if (user.IsInRole("Comprador")) return "Comprador";
            if (user.IsInRole("Admin")) return "Admin";

            // Fallback para Claim (sistema antigo)
            return user.FindFirstValue("TipoUtilizador");
        }
    }
}

