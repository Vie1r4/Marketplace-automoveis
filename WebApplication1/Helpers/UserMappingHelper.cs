using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using System.Security.Claims;

namespace WebApplication1.Helpers
{
    /// <summary>
    /// Helper para mapear entre Identity User ID (string) e IDs antigos (int)
    /// </summary>
    public static class UserMappingHelper
    {
        /// <summary>
        /// Obtém o ID antigo (int) a partir do Identity User ID (string)
        /// </summary>
        public static async Task<int?> GetOldUserIdAsync(string identityUserId, MarketplaceVeiculosContext context)
        {
            var mapping = await context.UserMappings
                .FirstOrDefaultAsync(m => m.IdentityUserId == identityUserId);
            
            return mapping?.OldAuthId;
        }

        /// <summary>
        /// Obtém o ID antigo (int) a partir do utilizador atual
        /// </summary>
        public static async Task<int?> GetOldUserIdFromUserAsync(ClaimsPrincipal user, MarketplaceVeiculosContext context)
        {
            var identityUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(identityUserId))
            {
                // Tentar obter do sistema antigo
                var oldId = user.FindFirstValue("AuthId");
                if (int.TryParse(oldId, out var intId))
                {
                    return intId;
                }
                return null;
            }

            return await GetOldUserIdAsync(identityUserId, context);
        }

        /// <summary>
        /// Obtém o ID do utilizador para uso nos controllers (compatível com ambos sistemas)
        /// </summary>
        public static async Task<int> GetUserIdForControllersAsync(ClaimsPrincipal user, MarketplaceVeiculosContext context)
        {
            // Se for sistema antigo (int ID)
            var oldIdClaim = user.FindFirstValue("AuthId");
            if (int.TryParse(oldIdClaim, out var oldId))
            {
                return oldId;
            }

            // Se for Identity (string ID), buscar mapeamento
            var identityUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(identityUserId))
            {
                var mappedId = await GetOldUserIdAsync(identityUserId, context);
                if (mappedId.HasValue)
                {
                    return mappedId.Value;
                }
            }

            throw new InvalidOperationException("Não foi possível determinar o ID do utilizador.");
        }
    }
}

