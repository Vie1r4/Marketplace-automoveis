using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers
{
    public class AdminController : Controller
    {
        private readonly MarketplaceVeiculosContext _marketplaceContext;
        private readonly ApplicationDbContext _identityContext;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            MarketplaceVeiculosContext marketplaceContext,
            ApplicationDbContext identityContext,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _marketplaceContext = marketplaceContext;
            _identityContext = identityContext;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // Método público para criar o primeiro Admin (apenas se não existir nenhum)
        [AllowAnonymous]
        [HttpGet]
        public IActionResult CreateFirstAdmin()
        {
            // Verificar se já existe algum admin
            var hasAdmin = _userManager.GetUsersInRoleAsync("Admin").Result.Any();
            if (hasAdmin)
            {
                TempData["ErrorMessage"] = "Já existe um administrador no sistema. Faça login como administrador para criar mais.";
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFirstAdmin(CreateAdminViewModel model)
        {
            // Verificar se já existe algum admin
            var existingAdmins = await _userManager.GetUsersInRoleAsync("Admin");
            if (existingAdmins.Any())
            {
                TempData["ErrorMessage"] = "Já existe um administrador no sistema. Faça login como administrador para criar mais.";
                return RedirectToAction("Index", "Home");
            }

            if (ModelState.IsValid)
            {
                // Criar utilizador
                var user = new ApplicationUser
                {
                    UserName = model.UserName,
                    Email = model.Email,
                    EmailConfirmed = true,
                    NomeCompleto = model.NomeCompleto,
                    TipoUtilizador = "Admin",
                    EstadoConta = "Ativo",
                    DataRegisto = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Garantir que o role Admin existe
                    if (!await _roleManager.RoleExistsAsync("Admin"))
                    {
                        await _roleManager.CreateAsync(new IdentityRole("Admin"));
                    }

                    // Adicionar ao role Admin
                    await _userManager.AddToRoleAsync(user, "Admin");

                    // Criar UserMapping
                    var userMapping = new UserMapping
                    {
                        IdentityUserId = user.Id,
                        TipoUtilizador = "Admin"
                    };
                    _marketplaceContext.UserMappings.Add(userMapping);

                    // Criar Autenticado para compatibilidade
                    var autenticado = new Autenticado
                    {
                        Email = user.Email!,
                        Username = user.UserName,
                        PasswordHash = "MIGRATED_TO_IDENTITY",
                        TipoUtilizador = "Admin",
                        EstadoConta = "Ativo",
                        DataRegisto = DateTime.UtcNow
                    };
                    _marketplaceContext.Autenticados.Add(autenticado);
                    await _marketplaceContext.SaveChangesAsync();

                    userMapping.OldAuthId = autenticado.AuthId;
                    await _marketplaceContext.SaveChangesAsync();

                    // Criar Admin
                    var admin = new Admin
                    {
                        AdminId = autenticado.AuthId,
                        NomeCompleto = user.NomeCompleto ?? user.UserName!,
                        NivelAcesso = 1
                    };
                    _marketplaceContext.Admins.Add(admin);
                    await _marketplaceContext.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Conta de administrador criada com sucesso! Pode fazer login agora.";
                    return RedirectToAction("Login", "Account");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ResetDatabase()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetDatabaseConfirmed()
        {
            try
            {
                // 1. Apagar dados relacionados a anúncios (respeitando foreign keys)
                
                // Mensagens (dentro de Conversas)
                var mensagens = await _marketplaceContext.Mensagems.ToListAsync();
                _marketplaceContext.Mensagems.RemoveRange(mensagens);
                await _marketplaceContext.SaveChangesAsync();

                // Conversas
                var conversas = await _marketplaceContext.Conversas.ToListAsync();
                _marketplaceContext.Conversas.RemoveRange(conversas);
                await _marketplaceContext.SaveChangesAsync();

                // Propostas
                var propostas = await _marketplaceContext.Proposta.ToListAsync();
                _marketplaceContext.Proposta.RemoveRange(propostas);
                await _marketplaceContext.SaveChangesAsync();

                // Favoritos
                var favoritos = await _marketplaceContext.Favoritos.ToListAsync();
                _marketplaceContext.Favoritos.RemoveRange(favoritos);
                await _marketplaceContext.SaveChangesAsync();

                // Avaliações de Vendedor
                var avaliacoes = await _marketplaceContext.AvaliacaoVendedors.ToListAsync();
                _marketplaceContext.AvaliacaoVendedors.RemoveRange(avaliacoes);
                await _marketplaceContext.SaveChangesAsync();

                // Imagens de Anúncios
                var imagens = await _marketplaceContext.ImagemAnuncios.ToListAsync();
                _marketplaceContext.ImagemAnuncios.RemoveRange(imagens);
                await _marketplaceContext.SaveChangesAsync();

                // Anuncio_Extra (tabela de junção) - usar SQL direto
                await _marketplaceContext.Database.ExecuteSqlRawAsync("DELETE FROM Anuncio_Extra");
                
                // Anúncios
                var anuncios = await _marketplaceContext.Anuncios.ToListAsync();
                _marketplaceContext.Anuncios.RemoveRange(anuncios);
                await _marketplaceContext.SaveChangesAsync();

                // 2. Apagar dados relacionados a utilizadores

                // LogAcoes
                var logs = await _marketplaceContext.LogAcoes.ToListAsync();
                _marketplaceContext.LogAcoes.RemoveRange(logs);
                await _marketplaceContext.SaveChangesAsync();

                // UserMappings
                var userMappings = await _marketplaceContext.UserMappings.ToListAsync();
                _marketplaceContext.UserMappings.RemoveRange(userMappings);
                await _marketplaceContext.SaveChangesAsync();

                // Vendedores
                var vendedores = await _marketplaceContext.Vendedors.ToListAsync();
                _marketplaceContext.Vendedors.RemoveRange(vendedores);
                await _marketplaceContext.SaveChangesAsync();

                // Compradores
                var compradores = await _marketplaceContext.Compradors.ToListAsync();
                _marketplaceContext.Compradors.RemoveRange(compradores);
                await _marketplaceContext.SaveChangesAsync();

                // Admins
                var admins = await _marketplaceContext.Admins.ToListAsync();
                _marketplaceContext.Admins.RemoveRange(admins);
                await _marketplaceContext.SaveChangesAsync();

                // Autenticados
                var autenticados = await _marketplaceContext.Autenticados.ToListAsync();
                _marketplaceContext.Autenticados.RemoveRange(autenticados);
                await _marketplaceContext.SaveChangesAsync();

                // 3. Apagar utilizadores do Identity
                var identityUsers = await _userManager.Users.ToListAsync();
                foreach (var user in identityUsers)
                {
                    // Remover roles do utilizador
                    var roles = await _userManager.GetRolesAsync(user);
                    await _userManager.RemoveFromRolesAsync(user, roles);

                    // Remover claims do utilizador
                    var claims = await _userManager.GetClaimsAsync(user);
                    foreach (var claim in claims)
                    {
                        await _userManager.RemoveClaimAsync(user, claim);
                    }

                    // Remover logins do utilizador
                    var logins = await _userManager.GetLoginsAsync(user);
                    foreach (var login in logins)
                    {
                        await _userManager.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
                    }

                    // Apagar utilizador (isto remove automaticamente tokens e outras relações)
                    await _userManager.DeleteAsync(user);
                }

                TempData["SuccessMessage"] = "Base de dados limpa com sucesso! Todos os utilizadores e anúncios foram removidos.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erro ao limpar a base de dados: {ex.Message}";
                return RedirectToAction("ResetDatabase");
            }
        }
    }
}

