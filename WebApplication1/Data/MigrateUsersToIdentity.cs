using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using BCrypt.Net;

namespace WebApplication1.Data
{
    /// <summary>
    /// Classe para migrar utilizadores da tabela Autenticado para ASP.NET Identity
    /// Mantém compatibilidade com dados existentes
    /// </summary>
    public static class MigrateUsersToIdentity
    {
        public static async Task MigrateAsync(
            MarketplaceVeiculosContext marketplaceContext,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            var existingUsers = await marketplaceContext.Autenticados.ToListAsync();
            
            foreach (var oldUser in existingUsers)
            {
                // Verificar se o utilizador já existe no Identity
                var existingIdentityUser = await userManager.FindByEmailAsync(oldUser.Email);
                
                if (existingIdentityUser == null)
                {
                    // Criar novo utilizador Identity
                    var newUser = new ApplicationUser
                    {
                        UserName = oldUser.Username ?? oldUser.Email,
                        Email = oldUser.Email,
                        EmailConfirmed = true, // Assumir que emails antigos estão confirmados
                        TipoUtilizador = oldUser.TipoUtilizador,
                        EstadoConta = oldUser.EstadoConta,
                        DataRegisto = oldUser.DataRegisto ?? DateTime.UtcNow,
                        UltimoLogin = oldUser.UltimoLogin
                    };

                    // Criar utilizador com password hash existente
                    // Nota: O Identity usa um formato diferente, então vamos criar uma nova password temporária
                    // e depois o utilizador terá de fazer reset
                    var result = await userManager.CreateAsync(newUser, "TempPassword123!");
                    
                    if (result.Succeeded)
                    {
                        // Atribuir role baseado no TipoUtilizador
                        var roleName = oldUser.TipoUtilizador;
                        if (await roleManager.RoleExistsAsync(roleName))
                        {
                            await userManager.AddToRoleAsync(newUser, roleName);
                        }

                        // Atualizar ID nas tabelas relacionadas se necessário
                        // Nota: Como Identity usa string ID e Autenticado usa int, 
                        // precisamos de uma estratégia de mapeamento
                        // Por agora, vamos manter ambas as tabelas
                    }
                }
            }
        }
    }
}

