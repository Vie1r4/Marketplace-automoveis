using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Data
{
    /// <summary>
    /// Classe para criar os Roles automaticamente na base de dados
    /// Seguindo o Tutorial Class 8
    /// </summary>
    public static class SeedRoles
    {
        public static async Task SeedAsync(RoleManager<IdentityRole> roleManager)
        {
            // Lista de roles a criar
            string[] roles = { "Admin", "Vendedor", "Comprador" };

            foreach (var roleName in roles)
            {
                // Verifica se o role ja existe
                var roleExists = await roleManager.RoleExistsAsync(roleName);
                
                if (!roleExists)
                {
                    // Cria o role se nao existir
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }
    }
}

