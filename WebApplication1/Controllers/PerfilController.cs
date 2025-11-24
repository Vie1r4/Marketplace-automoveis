using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using WebApplication1.Helpers;
using Microsoft.AspNetCore.Identity;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    [Authorize] // Exige que o utilizador esteja logado
    public class PerfilController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PerfilController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // --- [GET] /Perfil/Index ---
        public async Task<IActionResult> Index()
        {
            var userId = UserHelper.GetUserId(User);
            var vendedor = await _context.Vendedors.FindAsync(userId);

            // Se o perfil não existir, criar automaticamente usando dados do ApplicationUser
            if (vendedor == null)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return NotFound("Utilizador não encontrado.");
                }

                // Verificar se o utilizador é realmente vendedor
                if (!User.IsInRole("Vendedor"))
                {
                    return Forbid("Apenas vendedores podem aceder a esta página.");
                }

                // Criar perfil de vendedor automaticamente
                vendedor = new Vendedor
                {
                    VendedorId = user.Id,
                    NomeCompleto = user.NomeCompleto ?? user.UserName ?? user.Email ?? "Vendedor",
                    Telefone = null,
                    Nif = null,
                    Morada = null,
                    Localidade = null,
                    CodigoPostal = null,
                    FotoPerfilUrl = null,
                    RatingMedio = 0,
                    TotalAvaliacoes = 0
                };
                _context.Vendedors.Add(vendedor);
                await _context.SaveChangesAsync();

                // Recarregar
                vendedor = await _context.Vendedors.FindAsync(userId);
            }

            var meusAnuncios = await _context.Anuncios
                .Where(a => a.VendedorId == userId)
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .Include(a => a.ImagemAnuncios)
                .OrderByDescending(a => a.DataPublicacao)
                .ToListAsync();

            // Carregar propostas recebidas para os anúncios do vendedor
            var anunciosIds = meusAnuncios.Select(a => a.AnuncioId).ToList();
            var todasPropostas = await _context.Proposta
                .Where(p => anunciosIds.Contains(p.AnuncioId))
                .Include(p => p.Anuncio)
                    .ThenInclude(a => a.Modelo)
                        .ThenInclude(m => m.Marca)
                .Include(p => p.Comprador)
                .OrderByDescending(p => p.DataProposta)
                .ToListAsync();

            // Separar propostas ativas (pendentes) do histórico (aceites/recusadas)
            var propostasAtivas = todasPropostas
                .Where(p => p.EstadoProposta == "Pendente")
                .OrderByDescending(p => p.DataProposta)
                .ToList();

            var historicoPropostas = todasPropostas
                .Where(p => p.EstadoProposta == "Aceite" || p.EstadoProposta == "Recusada")
                .OrderByDescending(p => p.DataProposta)
                .ToList();

            // Calcular propostas pendentes
            var propostasPendentes = propostasAtivas.Count;

            // Carregar conversas do vendedor para mostrar mensagens não lidas
            var conversas = await _context.Conversas
                .Where(c => c.VendedorId == userId)
                .Include(c => c.Mensagems)
                .Include(c => c.Comprador)
                .ToListAsync();

            var mensagensNaoLidas = conversas
                .SelectMany(c => c.Mensagems)
                .Count(m => m.DestinatarioId == userId && m.Lida == false);

            // Obter email e username do Identity
            var identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ApplicationUser? applicationUser = null;
            string email = string.Empty;
            string userName = string.Empty;
            
            if (!string.IsNullOrEmpty(identityUserId))
            {
                applicationUser = await _userManager.FindByIdAsync(identityUserId);
                if (applicationUser != null)
                {
                    email = applicationUser.Email ?? string.Empty;
                    userName = applicationUser.UserName ?? string.Empty;
                }
            }

            var viewModel = new PerfilViewModel
            {
                FormularioPerfil = new EditarPerfilViewModel
                {
                    NomeCompleto = vendedor.NomeCompleto,
                    Telefone = vendedor.Telefone,
                    NIF = vendedor.Nif,
                    Morada = vendedor.Morada,
                    Localidade = vendedor.Localidade,
                    CodigoPostal = vendedor.CodigoPostal
                },
                MeusAnuncios = meusAnuncios,
                PropostasRecebidas = todasPropostas, // Manter para compatibilidade
                PropostasAtivas = propostasAtivas,
                HistoricoPropostas = historicoPropostas
            };

            ViewBag.PropostasPendentes = propostasPendentes;
            ViewBag.MensagensNaoLidas = mensagensNaoLidas;
            ViewBag.Email = email;
            ViewBag.UserName = userName;

            return View(viewModel);
        }


        // --- [POST] /Perfil/EditarPerfil ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        // [Bind(Prefix = "FormularioPerfil")] -> Esta é a correção que fizemos
        public async Task<IActionResult> EditarPerfil([Bind(Prefix = "FormularioPerfil")] EditarPerfilViewModel form)
        {
            var userId = UserHelper.GetUserId(User);

            if (!ModelState.IsValid)
            {
                // Se o formulário falhar, recarrega a página.
                var meusAnuncios = await _context.Anuncios
                    .Where(a => a.VendedorId == userId)
                    .Include(a => a.ImagemAnuncios)
                    .OrderByDescending(a => a.DataPublicacao)
                    .ToListAsync();

                var viewModel = new PerfilViewModel
                {
                    FormularioPerfil = form, // Devolve o formulário com os erros de validação
                    MeusAnuncios = meusAnuncios // Recarrega os anúncios
                };

                // O erro CS1002 estava aqui. A linha 'Get-Help' foi removida.
                return View("Index", viewModel);
            }

            // --- Se o ModelState for Válido ---
            var vendedor = await _context.Vendedors.FindAsync(userId);
            if (vendedor == null)
            {
                return NotFound();
            }

            vendedor.NomeCompleto = form.NomeCompleto;
            vendedor.Telefone = form.Telefone;
            vendedor.Nif = form.NIF;
            vendedor.Morada = form.Morada;
            vendedor.Localidade = form.Localidade;
            vendedor.CodigoPostal = form.CodigoPostal;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Perfil atualizado com sucesso!";
            return RedirectToAction("Index");
        }
    }
}