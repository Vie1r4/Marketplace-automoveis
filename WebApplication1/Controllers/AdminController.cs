using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using WebApplication1.Services;
using WebApplication1.Helpers;

namespace WebApplication1.Controllers
{
    public class AdminController : Controller
    {
        private readonly MarketplaceVeiculosContext _marketplaceContext;
        private readonly ApplicationDbContext _identityContext;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILoggingService _loggingService;

        public AdminController(
            MarketplaceVeiculosContext marketplaceContext,
            ApplicationDbContext identityContext,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILoggingService loggingService)
        {
            _marketplaceContext = marketplaceContext;
            _identityContext = identityContext;
            _userManager = userManager;
            _roleManager = roleManager;
            _loggingService = loggingService;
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

        // ============================================
        // DASHBOARD
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var viewModel = new AdminDashboardViewModel
            {
                TotalUtilizadores = await _userManager.Users.CountAsync(),
                TotalVendedores = (await _userManager.GetUsersInRoleAsync("Vendedor")).Count,
                TotalCompradores = (await _userManager.GetUsersInRoleAsync("Comprador")).Count,
                TotalAdmins = (await _userManager.GetUsersInRoleAsync("Admin")).Count,
                TotalAnuncios = await _marketplaceContext.Anuncios.CountAsync(),
                AnunciosPendentes = await _marketplaceContext.Anuncios.CountAsync(a => a.EstadoAnuncio == "Pendente"),
                AnunciosAtivos = await _marketplaceContext.Anuncios.CountAsync(a => a.EstadoAnuncio == "Ativo"),
                TotalPropostas = await _marketplaceContext.Proposta.CountAsync(),
                PropostasPendentes = await _marketplaceContext.Proposta.CountAsync(p => p.EstadoProposta == "Pendente"),
                TotalConversas = await _marketplaceContext.Conversas.CountAsync(),
                UtilizadoresBloqueados = await _userManager.Users.CountAsync(u => u.EstadoConta == "Bloqueado"),
                UtilizadoresAtivos = await _userManager.Users.CountAsync(u => u.EstadoConta == "Ativo")
            };

            // Últimos logs para contexto rápido no dashboard
            var ultimosLogs = await _marketplaceContext.LogAcoes
                .Include(l => l.Auth)
                .OrderByDescending(l => l.Timestamp)
                .Take(5)
                .ToListAsync();

            ViewBag.UltimosLogs = ultimosLogs;

            return View(viewModel);
        }

        // ============================================
        // GESTÃO DE UTILIZADORES
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Users(string? searchTerm, string? filterRole, string? filterStatus, int page = 1)
        {
            const int pageSize = 20;
            var query = _userManager.Users.AsQueryable();

            // Filtros
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(u => 
                    u.Email != null && u.Email.Contains(searchTerm) || 
                    (u.UserName != null && u.UserName.Contains(searchTerm)) || 
                    (u.NomeCompleto != null && u.NomeCompleto.Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(filterRole))
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(filterRole);
                var userIds = usersInRole.Select(u => u.Id).ToList();
                query = query.Where(u => userIds.Contains(u.Id));
            }

            if (!string.IsNullOrWhiteSpace(filterStatus))
            {
                query = query.Where(u => u.EstadoConta == filterStatus);
            }

            var totalUsers = await query.CountAsync();
            var users = await query
                .OrderByDescending(u => u.DataRegisto)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var userInfos = new List<UserInfo>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "N/A";
                
                var userMapping = await _marketplaceContext.UserMappings
                    .FirstOrDefaultAsync(m => m.IdentityUserId == user.Id);

                var totalAnuncios = 0;
                var totalPropostas = 0;
                if (userMapping?.OldAuthId.HasValue == true)
                {
                    totalAnuncios = await _marketplaceContext.Anuncios
                        .CountAsync(a => a.VendedorId == userMapping.OldAuthId.Value);
                    totalPropostas = await _marketplaceContext.Proposta
                        .CountAsync(p => p.CompradorId == userMapping.OldAuthId.Value);
                }

                userInfos.Add(new UserInfo
                {
                    Id = user.Id,
                    Email = user.Email ?? "",
                    UserName = user.UserName,
                    NomeCompleto = user.NomeCompleto,
                    Role = role,
                    EstadoConta = user.EstadoConta,
                    DataRegisto = user.DataRegisto,
                    UltimoLogin = user.UltimoLogin,
                    OldAuthId = userMapping?.OldAuthId,
                    TotalAnuncios = totalAnuncios,
                    TotalPropostas = totalPropostas
                });
            }

            var viewModel = new AdminUserListViewModel
            {
                Users = userInfos,
                SearchTerm = searchTerm,
                FilterRole = filterRole,
                FilterStatus = filterStatus,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(totalUsers / (double)pageSize),
                TotalUsers = totalUsers
            };

            return View(viewModel);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> UserDetails(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Utilizador não encontrado.";
                return RedirectToAction("Users");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var userMapping = await _marketplaceContext.UserMappings
                .FirstOrDefaultAsync(m => m.IdentityUserId == user.Id);

            var anuncios = new List<Anuncio>();
            var propostas = new List<Propostum>();
            var conversas = new List<Conversa>();

            if (userMapping?.OldAuthId.HasValue == true)
            {
                anuncios = await _marketplaceContext.Anuncios
                    .Include(a => a.Modelo).ThenInclude(m => m.Marca)
                    .Include(a => a.Vendedor)
                    .Where(a => a.VendedorId == userMapping.OldAuthId.Value)
                    .ToListAsync();

                propostas = await _marketplaceContext.Proposta
                    .Include(p => p.Anuncio).ThenInclude(a => a.Modelo).ThenInclude(m => m.Marca)
                    .Where(p => p.CompradorId == userMapping.OldAuthId.Value)
                    .ToListAsync();

                conversas = await _marketplaceContext.Conversas
                    .Include(c => c.Anuncio)
                    .Where(c => c.CompradorId == userMapping.OldAuthId.Value || 
                               c.VendedorId == userMapping.OldAuthId.Value)
                    .ToListAsync();
            }

            ViewBag.User = user;
            ViewBag.Roles = roles;
            ViewBag.Anuncios = anuncios;
            ViewBag.Propostas = propostas;
            ViewBag.Conversas = conversas;
            ViewBag.UserMapping = userMapping;

            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Utilizador não encontrado." });
            }

            // Não permitir bloquear a si mesmo
            if (user.Id == _userManager.GetUserId(User))
            {
                return Json(new { success = false, message = "Não pode bloquear a sua própria conta." });
            }

            user.EstadoConta = "Bloqueado";
            user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100); // Bloquear permanentemente
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // Nota: não atualizamos mais a tabela legacy Autenticado.EstadoConta
                // para evitar conflitos com o CHECK constraint existente na base de dados.
                // O bloqueio efetivo é feito via Identity (LockoutEnd / EstadoConta).
                // Registrar ação no log
                var adminAuthId = await UserMappingHelper.GetUserIdForControllersAsync(User, _marketplaceContext);
                await _loggingService.LogActionAsync(adminAuthId, "Bloquear Utilizador", $"Utilizador bloqueado: {user.Email} (ID: {user.Id})");

                return Json(new { success = true, message = "Utilizador bloqueado com sucesso." });
            }

            return Json(new { success = false, message = "Erro ao bloquear utilizador." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnblockUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Utilizador não encontrado." });
            }

            user.EstadoConta = "Ativo";
            user.LockoutEnd = null;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // Nota: tal como em BlockUser, não mexemos na tabela legacy Autenticado
                // para não violar o CHECK constraint existente. O estado real é controlado em Identity.
                // Registrar ação no log
                var adminAuthId = await UserMappingHelper.GetUserIdForControllersAsync(User, _marketplaceContext);
                await _loggingService.LogActionAsync(adminAuthId, "Desbloquear Utilizador", $"Utilizador desbloqueado: {user.Email} (ID: {user.Id})");

                return Json(new { success = true, message = "Utilizador desbloqueado com sucesso." });
            }

            return Json(new { success = false, message = "Erro ao desbloquear utilizador." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Utilizador não encontrado." });
            }

            // Não permitir apagar a si mesmo
            if (user.Id == _userManager.GetUserId(User))
            {
                return Json(new { success = false, message = "Não pode apagar a sua própria conta." });
            }

            // Não permitir apagar se for o último admin
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            if (admins.Count == 1 && admins.First().Id == user.Id)
            {
                return Json(new { success = false, message = "Não pode apagar o último administrador do sistema." });
            }

            // Apagar dados relacionados
            var userMapping = await _marketplaceContext.UserMappings
                .FirstOrDefaultAsync(m => m.IdentityUserId == user.Id);

            if (userMapping?.OldAuthId.HasValue == true)
            {
                var oldAuthId = userMapping.OldAuthId.Value;

                // 1. Apagar anúncios do vendedor (com todas as dependências)
                var anuncios = await _marketplaceContext.Anuncios
                    .Include(a => a.ImagemAnuncios)
                    .Include(a => a.Conversas)
                    .Include(a => a.Favoritos)
                    .Include(a => a.Proposta)
                    .Include(a => a.AvaliacaoVendedors)
                    .Where(a => a.VendedorId == oldAuthId)
                    .ToListAsync();

                foreach (var anuncio in anuncios)
                {
                    // Apagar mensagens dentro das conversas primeiro
                    var conversasIds = anuncio.Conversas.Select(c => c.ConversaId).ToList();
                    if (conversasIds.Any())
                    {
                        var mensagens = await _marketplaceContext.Mensagems
                            .Where(m => conversasIds.Contains(m.ConversaId))
                            .ToListAsync();
                        _marketplaceContext.Mensagems.RemoveRange(mensagens);
                    }

                    // Apagar conversas relacionadas
                    _marketplaceContext.Conversas.RemoveRange(anuncio.Conversas);
                    
                    // Apagar favoritos relacionados
                    _marketplaceContext.Favoritos.RemoveRange(anuncio.Favoritos);
                    
                    // Apagar propostas relacionadas
                    _marketplaceContext.Proposta.RemoveRange(anuncio.Proposta);
                    
                    // Apagar avaliações relacionadas
                    _marketplaceContext.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                    
                    // Apagar imagens
                    _marketplaceContext.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                    
                    // Apagar relações Anuncio_Extra
                    await _marketplaceContext.Database.ExecuteSqlRawAsync(
                        "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", anuncio.AnuncioId);
                }

                // Apagar anúncios
                _marketplaceContext.Anuncios.RemoveRange(anuncios);
                await _marketplaceContext.SaveChangesAsync();

                // 2. Apagar propostas do comprador (que não foram apagadas acima)
                var propostas = await _marketplaceContext.Proposta
                    .Include(p => p.Mensagems)
                    .Where(p => p.CompradorId == oldAuthId)
                    .ToListAsync();
                
                // Apagar mensagens relacionadas às propostas primeiro
                foreach (var proposta in propostas)
                {
                    if (proposta.Mensagems.Any())
                    {
                        _marketplaceContext.Mensagems.RemoveRange(proposta.Mensagems);
                    }
                }
                await _marketplaceContext.SaveChangesAsync();
                
                // Apagar propostas
                _marketplaceContext.Proposta.RemoveRange(propostas);
                await _marketplaceContext.SaveChangesAsync();

                // 3. Apagar conversas restantes (que não foram apagadas acima)
                var conversasRestantes = await _marketplaceContext.Conversas
                    .Where(c => c.CompradorId == oldAuthId || c.VendedorId == oldAuthId)
                    .ToListAsync();
                
                // Apagar mensagens dessas conversas primeiro
                var conversasRestantesIds = conversasRestantes.Select(c => c.ConversaId).ToList();
                if (conversasRestantesIds.Any())
                {
                    var mensagensRestantes = await _marketplaceContext.Mensagems
                        .Where(m => conversasRestantesIds.Contains(m.ConversaId))
                        .ToListAsync();
                    _marketplaceContext.Mensagems.RemoveRange(mensagensRestantes);
                    await _marketplaceContext.SaveChangesAsync();
                }
                
                // Apagar conversas
                _marketplaceContext.Conversas.RemoveRange(conversasRestantes);
                await _marketplaceContext.SaveChangesAsync();

                // Apagar favoritos
                var favoritos = await _marketplaceContext.Favoritos
                    .Where(f => f.CompradorId == oldAuthId)
                    .ToListAsync();
                _marketplaceContext.Favoritos.RemoveRange(favoritos);

                // Apagar avaliações
                var avaliacoes = await _marketplaceContext.AvaliacaoVendedors
                    .Where(a => a.VendedorId == oldAuthId || a.CompradorId == oldAuthId)
                    .ToListAsync();
                _marketplaceContext.AvaliacaoVendedors.RemoveRange(avaliacoes);

                // Apagar perfis
                var vendedor = await _marketplaceContext.Vendedors
                    .FirstOrDefaultAsync(v => v.VendedorId == oldAuthId);
                if (vendedor != null)
                {
                    _marketplaceContext.Vendedors.Remove(vendedor);
                }

                var comprador = await _marketplaceContext.Compradors
                    .FirstOrDefaultAsync(c => c.CompradorId == oldAuthId);
                if (comprador != null)
                {
                    _marketplaceContext.Compradors.Remove(comprador);
                }

                var admin = await _marketplaceContext.Admins
                    .FirstOrDefaultAsync(a => a.AdminId == oldAuthId);
                if (admin != null)
                {
                    _marketplaceContext.Admins.Remove(admin);
                }

                // Apagar Autenticado
                var autenticado = await _marketplaceContext.Autenticados
                    .FirstOrDefaultAsync(a => a.AuthId == oldAuthId);
                if (autenticado != null)
                {
                    _marketplaceContext.Autenticados.Remove(autenticado);
                }

                // Apagar UserMapping
                _marketplaceContext.UserMappings.Remove(userMapping);

                await _marketplaceContext.SaveChangesAsync();
            }

            // Apagar utilizador do Identity
            var userEmail = user.Email; // Guardar antes de apagar
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                // Registrar ação no log
                var adminAuthId = await UserMappingHelper.GetUserIdForControllersAsync(User, _marketplaceContext);
                await _loggingService.LogActionAsync(adminAuthId, "Apagar Utilizador", $"Utilizador apagado: {userEmail} (ID: {id})");

                return Json(new { success = true, message = "Utilizador apagado com sucesso." });
            }

            return Json(new { success = false, message = "Erro ao apagar utilizador." });
        }

        // ============================================
        // GESTÃO DE ANÚNCIOS
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Anuncios(string? searchTerm, string? filterStatus, int page = 1)
        {
            const int pageSize = 20;
            var query = _marketplaceContext.Anuncios
                .Include(a => a.Modelo).ThenInclude(m => m.Marca)
                .Include(a => a.Vendedor)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(a => 
                    a.Titulo.Contains(searchTerm) || 
                    a.Descricao!.Contains(searchTerm) ||
                    a.Modelo.Nome.Contains(searchTerm) ||
                    a.Modelo.Marca.Nome.Contains(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(filterStatus))
            {
                query = query.Where(a => a.EstadoAnuncio == filterStatus);
            }

            var totalAnuncios = await query.CountAsync();
            var anuncios = await query
                .OrderByDescending(a => a.DataPublicacao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.FilterStatus = filterStatus;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalAnuncios / (double)pageSize);
            ViewBag.TotalAnuncios = totalAnuncios;

            return View(anuncios);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAnuncio(int id)
        {
            var anuncio = await _marketplaceContext.Anuncios.FindAsync(id);
            if (anuncio == null)
            {
                return Json(new { success = false, message = "Anúncio não encontrado." });
            }

            anuncio.EstadoAnuncio = "Ativo";
            await _marketplaceContext.SaveChangesAsync();

            return Json(new { success = true, message = "Anúncio aprovado com sucesso." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAnuncio(int id)
        {
            var anuncio = await _marketplaceContext.Anuncios.FindAsync(id);
            if (anuncio == null)
            {
                return Json(new { success = false, message = "Anúncio não encontrado." });
            }

            anuncio.EstadoAnuncio = "Rejeitado";
            await _marketplaceContext.SaveChangesAsync();

            // Registrar ação no log
            var adminAuthId = await UserMappingHelper.GetUserIdForControllersAsync(User, _marketplaceContext);
            await _loggingService.LogActionAsync(adminAuthId, "Rejeitar Anúncio", $"Anúncio rejeitado: {anuncio.Titulo} (ID: {id})");

            return Json(new { success = true, message = "Anúncio rejeitado com sucesso." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAnuncio(int id)
        {
            try
            {
                var anuncio = await _marketplaceContext.Anuncios
                    .Include(a => a.ImagemAnuncios)
                    .Include(a => a.Conversas)
                    .Include(a => a.Favoritos)
                    .Include(a => a.Proposta)
                    .Include(a => a.AvaliacaoVendedors)
                    .FirstOrDefaultAsync(a => a.AnuncioId == id);
                
                if (anuncio == null)
                {
                    return Json(new { success = false, message = "Anúncio não encontrado." });
                }

                // 1. Apagar mensagens dentro das conversas primeiro
                var conversasIds = anuncio.Conversas.Select(c => c.ConversaId).ToList();
                if (conversasIds.Any())
                {
                    var mensagens = await _marketplaceContext.Mensagems
                        .Where(m => conversasIds.Contains(m.ConversaId))
                        .ToListAsync();
                    _marketplaceContext.Mensagems.RemoveRange(mensagens);
                    await _marketplaceContext.SaveChangesAsync();
                }

                // 2. Apagar conversas relacionadas ao anúncio
                _marketplaceContext.Conversas.RemoveRange(anuncio.Conversas);
                
                // 3. Apagar favoritos relacionados ao anúncio
                _marketplaceContext.Favoritos.RemoveRange(anuncio.Favoritos);
                
                // 4. Apagar propostas relacionadas ao anúncio
                _marketplaceContext.Proposta.RemoveRange(anuncio.Proposta);
                
                // 5. Apagar avaliações relacionadas ao anúncio
                _marketplaceContext.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                
                // 6. Apagar imagens
                _marketplaceContext.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                
                // 7. Apagar relações Anuncio_Extra
                await _marketplaceContext.Database.ExecuteSqlRawAsync(
                    "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", id);

                // 8. Apagar anúncio
                var tituloAnuncio = anuncio.Titulo; // Guardar antes de apagar
                _marketplaceContext.Anuncios.Remove(anuncio);
                await _marketplaceContext.SaveChangesAsync();

                // Registrar ação no log
                var adminAuthId = await UserMappingHelper.GetUserIdForControllersAsync(User, _marketplaceContext);
                await _loggingService.LogActionAsync(adminAuthId, "Apagar Anúncio (Admin)", $"Anúncio apagado por admin: {tituloAnuncio} (ID: {id})");

                return Json(new { success = true, message = "Anúncio apagado com sucesso." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erro ao apagar anúncio: {ex.Message}" });
            }
        }

        // ============================================
        // GESTÃO DE PROPOSTAS
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Propostas(string? filterStatus, int page = 1)
        {
            const int pageSize = 20;
            var query = _marketplaceContext.Proposta
                .Include(p => p.Anuncio).ThenInclude(a => a.Modelo).ThenInclude(m => m.Marca)
                .Include(p => p.Comprador)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filterStatus))
            {
                query = query.Where(p => p.EstadoProposta == filterStatus);
            }

            var totalPropostas = await query.CountAsync();
            var propostas = await query
                .OrderByDescending(p => p.DataProposta)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.FilterStatus = filterStatus;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalPropostas / (double)pageSize);
            ViewBag.TotalPropostas = totalPropostas;

            return View(propostas);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> PropostaDetails(int id)
        {
            var proposta = await _marketplaceContext.Proposta
                .Include(p => p.Anuncio).ThenInclude(a => a.Modelo).ThenInclude(m => m.Marca)
                .Include(p => p.Comprador).ThenInclude(c => c.CompradorNavigation)
                .FirstOrDefaultAsync(p => p.PropostaId == id);

            if (proposta == null)
            {
                return NotFound("Proposta não encontrada.");
            }

            return View(proposta);
        }

        // ============================================
        // LOGS DE AÇÕES
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Logs(string? searchTerm, string? acaoFilter, string? origemFilter, int page = 1)
        {
            const int pageSize = 50;

            var query = _marketplaceContext.LogAcoes
                .Include(l => l.Auth)
                .AsQueryable();

            // Filtro de pesquisa (utilizador, email, ação ou detalhes)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                query = query.Where(l =>
                    (l.Auth != null && (
                        (l.Auth.Email != null && l.Auth.Email.Contains(term)) ||
                        (l.Auth.Username != null && l.Auth.Username.Contains(term))
                    )) ||
                    (l.Acao != null && l.Acao.Contains(term)) ||
                    (l.Detalhes != null && l.Detalhes.Contains(term))
                );
            }

            // Filtro por tipo de ação
            if (!string.IsNullOrWhiteSpace(acaoFilter))
            {
                query = query.Where(l => l.Acao == acaoFilter);
            }

            // Filtro por origem (Sistema / Utilizador)
            if (!string.IsNullOrWhiteSpace(origemFilter))
            {
                if (origemFilter == "Sistema")
                {
                    query = query.Where(l => l.AuthId == null);
                }
                else if (origemFilter == "Utilizador")
                {
                    query = query.Where(l => l.AuthId != null);
                }
            }

            var totalLogs = await query.CountAsync();

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Lista de ações distintas para o dropdown de filtro
            var acoes = await _marketplaceContext.LogAcoes
                .Select(l => l.Acao)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalLogs / (double)pageSize);
            ViewBag.TotalLogs = totalLogs;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.AcaoFilter = acaoFilter;
            ViewBag.OrigemFilter = origemFilter;
            ViewBag.Acoes = acoes;

            return View(logs);
        }

        // ============================================
        // LIMPAR CONTAS (MANTER APENAS CHASSOS)
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult LimparContasExcetoChassos()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LimparContasExcetoChassosConfirmed(string confirmText)
        {
            try
            {
                // Verificar confirmação
                if (confirmText?.Trim().ToUpper() != "APAGAR TUDO")
                {
                    TempData["ErrorMessage"] = "Confirmação inválida. Operação cancelada.";
                    return RedirectToAction("LimparContasExcetoChassos");
                }

                // Encontrar a conta "chassos" (pode ser por email ou username)
                var chassosUser = await _userManager.Users
                    .FirstOrDefaultAsync(u => 
                        (u.Email != null && u.Email.ToLowerInvariant().Contains("chassos")) ||
                        (u.UserName != null && u.UserName.ToLowerInvariant().Contains("chassos")));

                if (chassosUser == null)
                {
                    TempData["ErrorMessage"] = "Conta 'chassos' não encontrada. Operação cancelada por segurança.";
                    return RedirectToAction("Index");
                }

                var chassosUserMapping = await _marketplaceContext.UserMappings
                    .FirstOrDefaultAsync(m => m.IdentityUserId == chassosUser.Id);

                var chassosOldAuthId = chassosUserMapping?.OldAuthId;

                // Obter todos os utilizadores exceto chassos
                var usersToDelete = await _userManager.Users
                    .Where(u => u.Id != chassosUser.Id)
                    .ToListAsync();

                int deletedCount = 0;

                foreach (var user in usersToDelete)
                {
                    var userMapping = await _marketplaceContext.UserMappings
                        .FirstOrDefaultAsync(m => m.IdentityUserId == user.Id);

                    if (userMapping?.OldAuthId.HasValue == true)
                    {
                        var oldAuthId = userMapping.OldAuthId.Value;

                        // Apagar anúncios do vendedor (com todas as dependências)
                        var anuncios = await _marketplaceContext.Anuncios
                            .Include(a => a.ImagemAnuncios)
                            .Include(a => a.Conversas)
                            .Include(a => a.Favoritos)
                            .Include(a => a.Proposta)
                            .Include(a => a.AvaliacaoVendedors)
                            .Where(a => a.VendedorId == oldAuthId)
                            .ToListAsync();

                        foreach (var anuncio in anuncios)
                        {
                            // Apagar mensagens dentro das conversas primeiro
                            var conversasIds = anuncio.Conversas.Select(c => c.ConversaId).ToList();
                            if (conversasIds.Any())
                            {
                                var mensagens = await _marketplaceContext.Mensagems
                                    .Where(m => conversasIds.Contains(m.ConversaId))
                                    .ToListAsync();
                                _marketplaceContext.Mensagems.RemoveRange(mensagens);
                            }

                            // Apagar conversas relacionadas
                            _marketplaceContext.Conversas.RemoveRange(anuncio.Conversas);
                            
                            // Apagar favoritos relacionados
                            _marketplaceContext.Favoritos.RemoveRange(anuncio.Favoritos);
                            
                            // Apagar propostas relacionadas
                            _marketplaceContext.Proposta.RemoveRange(anuncio.Proposta);
                            
                            // Apagar avaliações relacionadas
                            _marketplaceContext.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                            
                            // Apagar imagens
                            _marketplaceContext.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                            
                            // Apagar relações Anuncio_Extra
                            await _marketplaceContext.Database.ExecuteSqlRawAsync(
                                "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", anuncio.AnuncioId);
                        }

                        // Apagar anúncios
                        _marketplaceContext.Anuncios.RemoveRange(anuncios);
                        await _marketplaceContext.SaveChangesAsync();

                        // Apagar propostas do comprador
                        var propostas = await _marketplaceContext.Proposta
                            .Include(p => p.Mensagems)
                            .Where(p => p.CompradorId == oldAuthId)
                            .ToListAsync();
                        
                        foreach (var proposta in propostas)
                        {
                            if (proposta.Mensagems.Any())
                            {
                                _marketplaceContext.Mensagems.RemoveRange(proposta.Mensagems);
                            }
                        }
                        await _marketplaceContext.SaveChangesAsync();
                        
                        _marketplaceContext.Proposta.RemoveRange(propostas);
                        await _marketplaceContext.SaveChangesAsync();

                        // Apagar conversas restantes
                        var conversasRestantes = await _marketplaceContext.Conversas
                            .Where(c => c.CompradorId == oldAuthId || c.VendedorId == oldAuthId)
                            .ToListAsync();
                        
                        var conversasRestantesIds = conversasRestantes.Select(c => c.ConversaId).ToList();
                        if (conversasRestantesIds.Any())
                        {
                            var mensagensRestantes = await _marketplaceContext.Mensagems
                                .Where(m => conversasRestantesIds.Contains(m.ConversaId))
                                .ToListAsync();
                            _marketplaceContext.Mensagems.RemoveRange(mensagensRestantes);
                            await _marketplaceContext.SaveChangesAsync();
                        }
                        
                        _marketplaceContext.Conversas.RemoveRange(conversasRestantes);
                        await _marketplaceContext.SaveChangesAsync();

                        // Apagar favoritos
                        var favoritos = await _marketplaceContext.Favoritos
                            .Where(f => f.CompradorId == oldAuthId)
                            .ToListAsync();
                        _marketplaceContext.Favoritos.RemoveRange(favoritos);
                        
                        // Apagar avaliações
                        var avaliacoes = await _marketplaceContext.AvaliacaoVendedors
                            .Where(a => a.VendedorId == oldAuthId || a.CompradorId == oldAuthId)
                            .ToListAsync();
                        _marketplaceContext.AvaliacaoVendedors.RemoveRange(avaliacoes);
                        
                        // Apagar perfis
                        var vendedor = await _marketplaceContext.Vendedors
                            .FirstOrDefaultAsync(v => v.VendedorId == oldAuthId);
                        if (vendedor != null)
                        {
                            _marketplaceContext.Vendedors.Remove(vendedor);
                        }

                        var comprador = await _marketplaceContext.Compradors
                            .FirstOrDefaultAsync(c => c.CompradorId == oldAuthId);
                        if (comprador != null)
                        {
                            _marketplaceContext.Compradors.Remove(comprador);
                        }

                        var admin = await _marketplaceContext.Admins
                            .FirstOrDefaultAsync(a => a.AdminId == oldAuthId);
                        if (admin != null)
                        {
                            _marketplaceContext.Admins.Remove(admin);
                        }

                        // Apagar Autenticado
                        var autenticado = await _marketplaceContext.Autenticados
                            .FirstOrDefaultAsync(a => a.AuthId == oldAuthId);
                        if (autenticado != null)
                        {
                            _marketplaceContext.Autenticados.Remove(autenticado);
                        }

                        // Apagar UserMapping
                        _marketplaceContext.UserMappings.Remove(userMapping);
                        await _marketplaceContext.SaveChangesAsync();
                    }

                    // Remover roles do utilizador
                    var roles = await _userManager.GetRolesAsync(user);
                    if (roles.Any())
                    {
                        await _userManager.RemoveFromRolesAsync(user, roles);
                    }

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

                    // Apagar utilizador do Identity
                    var result = await _userManager.DeleteAsync(user);
                    if (result.Succeeded)
                    {
                        deletedCount++;
                    }
                }

                TempData["SuccessMessage"] = $"Limpeza concluída! {deletedCount} conta(s) apagada(s). A conta 'chassos' foi mantida.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erro ao limpar contas: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // ============================================
        // RESET DATABASE
        // ============================================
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

