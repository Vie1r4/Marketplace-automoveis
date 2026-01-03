using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using WebApplication1.Services;
using WebApplication1.Helpers;
using Microsoft.Extensions.Logging;

namespace WebApplication1.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILoggingService _loggingService;
        private readonly ILogger<AdminController>? _logger;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILoggingService loggingService,
            ILogger<AdminController>? logger = null)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _loggingService = loggingService;
            _logger = logger;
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

                    // Criar Admin usando user.Id (string) diretamente
                    var admin = new Admin
                    {
                        AdminId = user.Id, // Usar ID do Identity (string)
                        NomeCompleto = user.NomeCompleto ?? user.UserName!,
                        NivelAcesso = 1
                    };
                    _context.Admins.Add(admin);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Conta de administrador criada com sucesso! Pode fazer login agora.";
                    return Redirect("/Identity/Account/Login");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // Criar admin (quando já existem admins)
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CreateAdmin()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdmin(CreateAdminViewModel model)
        {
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

                    // Criar Admin usando user.Id (string) diretamente
                    var admin = new Admin
                    {
                        AdminId = user.Id,
                        NomeCompleto = user.NomeCompleto ?? user.UserName!,
                        NivelAcesso = 1
                    };
                    _context.Admins.Add(admin);
                    await _context.SaveChangesAsync();

                    var currentUserId = UserHelper.GetUserId(User);
                    await _loggingService.LogActionAsync(currentUserId, "Criar Admin", $"Admin criado: {user.Email}");

                    TempData["SuccessMessage"] = "Conta de administrador criada com sucesso!";
                    return RedirectToAction("Index");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // Reset da base de dados
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ResetDatabase()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetDatabaseConfirm()
        {
            try
            {
                // Log antes de apagar (depois já não vai funcionar)
                try
                {
                    var currentUserId = UserHelper.GetUserId(User);
                    await _loggingService.LogActionAsync(currentUserId, "Reset Database", "Início do reset da base de dados");
                }
                catch (Exception logEx)
                {
                    _logger?.LogWarning(logEx, "Não foi possível registar log antes do reset");
                }

                // Apagar base de dados
                _logger?.LogInformation("A apagar base de dados...");
                await _context.Database.EnsureDeletedAsync();

                // Aplicar migrações (isto cria a base de dados e todas as tabelas)
                // NÃO usar EnsureCreatedAsync() pois cria tabelas sem histórico de migrações
                _logger?.LogInformation("A criar base de dados e aplicar migrações...");
                await _context.Database.MigrateAsync();

                // Executar seed
                _logger?.LogInformation("A executar seed da base de dados...");
                var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
                
                await DataSeeder.SeedTiposComunsAsync(_context);
                await DataSeeder.SeedMarcasEModelosAsync(_context, env);
                await SeedRoles.SeedAsync(_roleManager);

                _logger?.LogInformation("Reset da base de dados concluído com sucesso.");
                TempData["SuccessMessage"] = "Base de dados resetada com sucesso! Todas as tabelas foram recriadas e o seed foi executado. Faça login novamente.";
                return Redirect("/Identity/Account/Logout");
            }
            catch (Microsoft.Data.SqlClient.SqlException sqlEx)
            {
                var errorMsg = $"Erro SQL ao resetar base de dados: {sqlEx.Message}";
                _logger?.LogError(sqlEx, errorMsg);
                TempData["ErrorMessage"] = errorMsg;
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                var errorMsg = $"Erro ao resetar base de dados: {ex.Message}";
                _logger?.LogError(ex, errorMsg);
                TempData["ErrorMessage"] = errorMsg;
                return RedirectToAction("Index");
            }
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
                TotalAnuncios = await _context.Anuncios.CountAsync(),
                AnunciosPendentes = await _context.Anuncios.CountAsync(a => a.EstadoAnuncio == "Pendente"),
                AnunciosAtivos = await _context.Anuncios.CountAsync(a => a.EstadoAnuncio == "Ativo"),
                TotalPropostas = await _context.Proposta.CountAsync(),
                PropostasPendentes = await _context.Proposta.CountAsync(p => p.EstadoProposta == "Pendente"),
                TotalConversas = await _context.Conversas.CountAsync(),
                UtilizadoresBloqueados = await _userManager.Users.CountAsync(u => u.EstadoConta == "Bloqueado"),
                UtilizadoresAtivos = await _userManager.Users.CountAsync(u => u.EstadoConta == "Ativo")
            };

            // Últimos logs para contexto rápido no dashboard
            var ultimosLogs = await _context.LogAcoes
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
                
                // Usar diretamente user.Id (string) para buscar dados
                var totalAnuncios = await _context.Anuncios
                    .CountAsync(a => a.VendedorId == user.Id);
                var totalPropostas = await _context.Proposta
                    .CountAsync(p => p.CompradorId == user.Id);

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

            // Usar diretamente user.Id (string) para buscar dados
            var anuncios = await _context.Anuncios
                .Include(a => a.Modelo).ThenInclude(m => m.Marca)
                .Include(a => a.Vendedor)
                .Where(a => a.VendedorId == user.Id)
                .ToListAsync();

            var propostas = await _context.Proposta
                .Include(p => p.Anuncio).ThenInclude(a => a.Modelo).ThenInclude(m => m.Marca)
                .Where(p => p.CompradorId == user.Id)
                .ToListAsync();

            var conversas = await _context.Conversas
                .Include(c => c.Anuncio)
                .Where(c => c.CompradorId == user.Id || 
                           c.VendedorId == user.Id)
                .ToListAsync();

            ViewBag.User = user;
            ViewBag.Roles = roles;
            ViewBag.Anuncios = anuncios;
            ViewBag.Propostas = propostas;
            ViewBag.Conversas = conversas;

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
                // Registrar ação no log
                var adminAuthId = UserHelper.GetUserId(User);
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
                // Registrar ação no log
                var adminAuthId = UserHelper.GetUserId(User);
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

            // Apagar dados relacionados usando user.Id (string) diretamente
            var userId = user.Id;

            // 1. Apagar anúncios do vendedor (com todas as dependências)
            var anuncios = await _context.Anuncios
                .Include(a => a.ImagemAnuncios)
                .Include(a => a.Conversas)
                .Include(a => a.Favoritos)
                .Include(a => a.Proposta)
                .Include(a => a.AvaliacaoVendedors)
                .Where(a => a.VendedorId == userId)
                .ToListAsync();

                foreach (var anuncio in anuncios)
                {
                    // Apagar mensagens dentro das conversas primeiro
                    var conversasIds = anuncio.Conversas.Select(c => c.ConversaId).ToList();
                    if (conversasIds.Any())
                    {
                        var mensagens = await _context.Mensagems
                            .Where(m => conversasIds.Contains(m.ConversaId))
                            .ToListAsync();
                        _context.Mensagems.RemoveRange(mensagens);
                    }

                    // Apagar conversas relacionadas
                    _context.Conversas.RemoveRange(anuncio.Conversas);
                    
                    // Apagar favoritos relacionados
                    _context.Favoritos.RemoveRange(anuncio.Favoritos);
                    
                    // Apagar propostas relacionadas
                    _context.Proposta.RemoveRange(anuncio.Proposta);
                    
                    // Apagar avaliações relacionadas
                    _context.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                    
                    // Apagar imagens físicas e registos
                    foreach (var imagem in anuncio.ImagemAnuncios)
                    {
                        try
                        {
                            // Tentar múltiplos caminhos possíveis
                            var caminhosPossiveis = new[]
                            {
                                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagem.ImagemUrl.TrimStart('/')),
                                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", imagem.ImagemUrl.TrimStart('/')),
                                Path.Combine(Environment.CurrentDirectory, "wwwroot", imagem.ImagemUrl.TrimStart('/'))
                            };

                            foreach (var filePath in caminhosPossiveis)
                            {
                                if (System.IO.File.Exists(filePath))
                                {
                                    System.IO.File.Delete(filePath);
                                    break; // Se apagou com sucesso, não precisa tentar outros caminhos
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // Log do erro mas continua a apagar
                            _logger?.LogWarning($"Erro ao apagar imagem {imagem.ImagemUrl}: {ex.Message}");
                        }
                    }
                    _context.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                    
                    // Apagar relações Anuncio_Extra
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", anuncio.AnuncioId);
                }

                // Apagar anúncios
                _context.Anuncios.RemoveRange(anuncios);
                await _context.SaveChangesAsync();

            // 2. Apagar propostas do comprador (que não foram apagadas acima)
            var propostas = await _context.Proposta
                .Include(p => p.Mensagems)
                .Where(p => p.CompradorId == userId)
                .ToListAsync();
                
            // Apagar mensagens relacionadas às propostas primeiro
            foreach (var proposta in propostas)
            {
                if (proposta.Mensagems.Any())
                {
                    _context.Mensagems.RemoveRange(proposta.Mensagems);
                }
            }
            await _context.SaveChangesAsync();
            
            // Apagar propostas
            _context.Proposta.RemoveRange(propostas);
            await _context.SaveChangesAsync();

            // 3. Apagar conversas restantes (que não foram apagadas acima)
            var conversasRestantes = await _context.Conversas
                .Where(c => c.CompradorId == userId || c.VendedorId == userId)
                .ToListAsync();
                
            // Apagar mensagens dessas conversas primeiro
            var conversasRestantesIds = conversasRestantes.Select(c => c.ConversaId).ToList();
            if (conversasRestantesIds.Any())
            {
                var mensagensRestantes = await _context.Mensagems
                    .Where(m => conversasRestantesIds.Contains(m.ConversaId))
                    .ToListAsync();
                _context.Mensagems.RemoveRange(mensagensRestantes);
                await _context.SaveChangesAsync();
            }
            
            // Apagar conversas
            _context.Conversas.RemoveRange(conversasRestantes);
            await _context.SaveChangesAsync();

            // Apagar favoritos
            var favoritos = await _context.Favoritos
                .Where(f => f.CompradorId == userId)
                .ToListAsync();
            _context.Favoritos.RemoveRange(favoritos);

            // Apagar avaliações
            var avaliacoes = await _context.AvaliacaoVendedors
                .Where(a => a.VendedorId == userId || a.CompradorId == userId)
                .ToListAsync();
            _context.AvaliacaoVendedors.RemoveRange(avaliacoes);

            // Apagar perfis
            var vendedor = await _context.Vendedors
                .FirstOrDefaultAsync(v => v.VendedorId == userId);
            if (vendedor != null)
            {
                _context.Vendedors.Remove(vendedor);
            }

            var comprador = await _context.Compradors
                .FirstOrDefaultAsync(c => c.CompradorId == userId);
            if (comprador != null)
            {
                _context.Compradors.Remove(comprador);
            }

            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.AdminId == userId);
            if (admin != null)
            {
                _context.Admins.Remove(admin);
            }

            await _context.SaveChangesAsync();

            // Apagar utilizador do Identity
            var userEmail = user.Email; // Guardar antes de apagar
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                // Registrar ação no log
                var adminAuthId = UserHelper.GetUserId(User);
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
            var query = _context.Anuncios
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
            var anuncio = await _context.Anuncios.FindAsync(id);
            if (anuncio == null)
            {
                return Json(new { success = false, message = "Anúncio não encontrado." });
            }

            anuncio.EstadoAnuncio = "Ativo";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Anúncio aprovado com sucesso." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAnuncio(int id)
        {
            var anuncio = await _context.Anuncios.FindAsync(id);
            if (anuncio == null)
            {
                return Json(new { success = false, message = "Anúncio não encontrado." });
            }

            anuncio.EstadoAnuncio = "Rejeitado";
            await _context.SaveChangesAsync();

            // Registrar ação no log
            var adminAuthId = UserHelper.GetUserId(User);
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
                var anuncio = await _context.Anuncios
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
                    var mensagens = await _context.Mensagems
                        .Where(m => conversasIds.Contains(m.ConversaId))
                        .ToListAsync();
                    _context.Mensagems.RemoveRange(mensagens);
                    await _context.SaveChangesAsync();
                }

                // 2. Apagar conversas relacionadas ao anúncio
                _context.Conversas.RemoveRange(anuncio.Conversas);
                
                // 3. Apagar favoritos relacionados ao anúncio
                _context.Favoritos.RemoveRange(anuncio.Favoritos);
                
                // 4. Apagar propostas relacionadas ao anúncio
                _context.Proposta.RemoveRange(anuncio.Proposta);
                
                // 5. Apagar avaliações relacionadas ao anúncio
                _context.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                
                // 6. Apagar imagens
                _context.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                
                // 7. Apagar relações Anuncio_Extra
                await _context.Database.ExecuteSqlRawAsync(
                    "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", id);

                // 8. Apagar anúncio
                var tituloAnuncio = anuncio.Titulo; // Guardar antes de apagar
                _context.Anuncios.Remove(anuncio);
                await _context.SaveChangesAsync();

                // Registrar ação no log
                var adminAuthId = UserHelper.GetUserId(User);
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
            var query = _context.Proposta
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
            var proposta = await _context.Proposta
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
            const int pageSize = 20;

            var query = _context.LogAcoes
                .Include(l => l.Auth)
                .AsQueryable();

            // Filtro de pesquisa (utilizador, email, ação ou detalhes)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                query = query.Where(l =>
                    (l.Auth != null && (
                        (l.Auth.Email != null && l.Auth.Email.Contains(term)) ||
                        (l.Auth.UserName != null && l.Auth.UserName.Contains(term))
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
            var acoes = await _context.LogAcoes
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

                // Obter todos os utilizadores exceto chassos
                var usersToDelete = await _userManager.Users
                    .Where(u => u.Id != chassosUser.Id)
                    .ToListAsync();

                int deletedCount = 0;

                foreach (var user in usersToDelete)
                {
                    var userId = user.Id;

                    // Apagar anúncios do vendedor (com todas as dependências)
                    var anuncios = await _context.Anuncios
                        .Include(a => a.ImagemAnuncios)
                        .Include(a => a.Conversas)
                        .Include(a => a.Favoritos)
                        .Include(a => a.Proposta)
                        .Include(a => a.AvaliacaoVendedors)
                        .Where(a => a.VendedorId == userId)
                        .ToListAsync();

                        foreach (var anuncio in anuncios)
                        {
                            // Apagar mensagens dentro das conversas primeiro
                            var conversasIds = anuncio.Conversas.Select(c => c.ConversaId).ToList();
                            if (conversasIds.Any())
                            {
                                var mensagens = await _context.Mensagems
                                    .Where(m => conversasIds.Contains(m.ConversaId))
                                    .ToListAsync();
                                _context.Mensagems.RemoveRange(mensagens);
                            }

                            // Apagar conversas relacionadas
                            _context.Conversas.RemoveRange(anuncio.Conversas);
                            
                            // Apagar favoritos relacionados
                            _context.Favoritos.RemoveRange(anuncio.Favoritos);
                            
                            // Apagar propostas relacionadas
                            _context.Proposta.RemoveRange(anuncio.Proposta);
                            
                            // Apagar avaliações relacionadas
                            _context.AvaliacaoVendedors.RemoveRange(anuncio.AvaliacaoVendedors);
                            
                            // Apagar imagens
                            _context.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);
                            
                            // Apagar relações Anuncio_Extra
                            await _context.Database.ExecuteSqlRawAsync(
                                "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", anuncio.AnuncioId);
                        }

                        // Apagar anúncios
                        _context.Anuncios.RemoveRange(anuncios);
                        await _context.SaveChangesAsync();

                    // Apagar propostas do comprador
                    var propostas = await _context.Proposta
                        .Include(p => p.Mensagems)
                        .Where(p => p.CompradorId == userId)
                        .ToListAsync();
                    
                    foreach (var proposta in propostas)
                    {
                        if (proposta.Mensagems.Any())
                        {
                            _context.Mensagems.RemoveRange(proposta.Mensagems);
                        }
                    }
                    await _context.SaveChangesAsync();
                    
                    _context.Proposta.RemoveRange(propostas);
                    await _context.SaveChangesAsync();

                    // Apagar conversas restantes
                    var conversasRestantes = await _context.Conversas
                        .Where(c => c.CompradorId == userId || c.VendedorId == userId)
                        .ToListAsync();
                        
                    var conversasRestantesIds = conversasRestantes.Select(c => c.ConversaId).ToList();
                    if (conversasRestantesIds.Any())
                    {
                        var mensagensRestantes = await _context.Mensagems
                            .Where(m => conversasRestantesIds.Contains(m.ConversaId))
                            .ToListAsync();
                        _context.Mensagems.RemoveRange(mensagensRestantes);
                        await _context.SaveChangesAsync();
                    }
                    
                    _context.Conversas.RemoveRange(conversasRestantes);
                    await _context.SaveChangesAsync();

                    // Apagar favoritos
                    var favoritos = await _context.Favoritos
                        .Where(f => f.CompradorId == userId)
                        .ToListAsync();
                    _context.Favoritos.RemoveRange(favoritos);
                    
                    // Apagar avaliações
                    var avaliacoes = await _context.AvaliacaoVendedors
                        .Where(a => a.VendedorId == userId || a.CompradorId == userId)
                        .ToListAsync();
                    _context.AvaliacaoVendedors.RemoveRange(avaliacoes);
                    
                    // Apagar perfis
                    var vendedor = await _context.Vendedors
                        .FirstOrDefaultAsync(v => v.VendedorId == userId);
                    if (vendedor != null)
                    {
                        _context.Vendedors.Remove(vendedor);
                    }

                    var comprador = await _context.Compradors
                        .FirstOrDefaultAsync(c => c.CompradorId == userId);
                    if (comprador != null)
                    {
                        _context.Compradors.Remove(comprador);
                    }

                    var admin = await _context.Admins
                        .FirstOrDefaultAsync(a => a.AdminId == userId);
                    if (admin != null)
                    {
                        _context.Admins.Remove(admin);
                    }

                    await _context.SaveChangesAsync();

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

    }
}

