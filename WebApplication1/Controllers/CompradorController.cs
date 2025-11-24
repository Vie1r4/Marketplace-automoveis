using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels.Comprador;
using WebApplication1.Helpers;
using Microsoft.AspNetCore.Identity;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pelas funcionalidades do Comprador
    /// </summary>
    [Authorize(Policy = "ApenasCompradores")]
    public class CompradorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CompradorController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        /// <summary>
        /// Exibe o perfil do comprador com suas informações, favoritos e propostas
        /// </summary>
        /// <returns>View do perfil do comprador</returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var compradorId = UserHelper.GetUserId(User);
            var comprador = await _context.Compradors
                .Include(c => c.Favoritos)
                    .ThenInclude(f => f.Anuncio)
                        .ThenInclude(a => a.Modelo)
                            .ThenInclude(m => m.Marca)
                .Include(c => c.Favoritos)
                    .ThenInclude(f => f.Anuncio)
                        .ThenInclude(a => a.ImagemAnuncios)
                .Include(c => c.Proposta)
                    .ThenInclude(p => p.Anuncio)
                        .ThenInclude(a => a.Modelo)
                            .ThenInclude(m => m.Marca)
                .FirstOrDefaultAsync(c => c.CompradorId == compradorId);

            // Se o perfil não existir, criar automaticamente usando dados do ApplicationUser
            if (comprador == null)
            {
                var user = await _userManager.FindByIdAsync(compradorId);
                if (user == null)
                {
                    return NotFound("Utilizador não encontrado.");
                }

                // Criar perfil de comprador automaticamente
                comprador = new Comprador
                {
                    CompradorId = user.Id,
                    NomeCompleto = user.NomeCompleto ?? user.UserName ?? user.Email ?? "Comprador",
                    Telefone = null,
                    Nif = null,
                    Morada = null,
                    Localidade = null,
                    CodigoPostal = null,
                    FotoPerfilUrl = null
                };
                _context.Compradors.Add(comprador);
                await _context.SaveChangesAsync();

                // Recarregar com includes
                comprador = await _context.Compradors
                    .Include(c => c.Favoritos)
                        .ThenInclude(f => f.Anuncio)
                            .ThenInclude(a => a.Modelo)
                                .ThenInclude(m => m.Marca)
                    .Include(c => c.Favoritos)
                        .ThenInclude(f => f.Anuncio)
                            .ThenInclude(a => a.ImagemAnuncios)
                    .Include(c => c.Proposta)
                        .ThenInclude(p => p.Anuncio)
                            .ThenInclude(a => a.Modelo)
                                .ThenInclude(m => m.Marca)
                    .FirstOrDefaultAsync(c => c.CompradorId == compradorId);
            }

            var favoritos = comprador.Favoritos.OrderByDescending(f => f.DataAdicionado).ToList();
            var propostas = comprador.Proposta.OrderByDescending(p => p.DataProposta).ToList();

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

            var propostasAtivas = propostas
                .Where(p => p.EstadoProposta == "Pendente")
                .OrderByDescending(p => p.DataProposta)
                .ToList();

            var historicoPropostas = propostas
                .Where(p => p.EstadoProposta != "Pendente")
                .OrderByDescending(p => p.DataProposta)
                .ToList();

            var viewModel = new PerfilCompradorViewModel
            {
                FormularioPerfil = new EditarPerfilCompradorViewModel
                {
                    NomeCompleto = comprador.NomeCompleto,
                    Telefone = comprador.Telefone,
                    NIF = comprador.Nif,
                    Morada = comprador.Morada,
                    Localidade = comprador.Localidade,
                    CodigoPostal = comprador.CodigoPostal
                },
                Favoritos = favoritos,
                Propostas = propostas,
                PropostasAtivas = propostasAtivas,
                HistoricoPropostas = historicoPropostas
            };

            ViewBag.Email = email;
            ViewBag.UserName = userName;

            return View(viewModel);
        }

        /// <summary>
        /// Processa o formulário de edição do perfil do comprador
        /// </summary>
        /// <param name="form">Dados do formulário</param>
        /// <returns>Redireciona para o Index ou retorna a view com erros</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarPerfil([Bind(Prefix = "FormularioPerfil")] EditarPerfilCompradorViewModel form)
        {
            var compradorId = UserHelper.GetUserId(User);

            if (!ModelState.IsValid)
            {
                // Se o formulário falhar, recarrega a página com os dados atuais
                var comprador = await _context.Compradors
                    .Include(c => c.Favoritos)
                        .ThenInclude(f => f.Anuncio)
                    .Include(c => c.Proposta)
                        .ThenInclude(p => p.Anuncio)
                    .FirstOrDefaultAsync(c => c.CompradorId == compradorId);

                if (comprador == null)
                {
                    return NotFound();
                }

                var viewModel = new PerfilCompradorViewModel
                {
                    FormularioPerfil = form,
                    Favoritos = comprador.Favoritos.OrderByDescending(f => f.DataAdicionado).ToList(),
                    Propostas = comprador.Proposta.OrderByDescending(p => p.DataProposta).ToList()
                };

                return View("Index", viewModel);
            }

            // Atualizar os dados do comprador
            var compradorAtualizar = await _context.Compradors.FindAsync(compradorId);
            if (compradorAtualizar == null)
            {
                return NotFound();
            }

            compradorAtualizar.NomeCompleto = form.NomeCompleto;
            compradorAtualizar.Telefone = form.Telefone;
            compradorAtualizar.Nif = form.NIF;
            compradorAtualizar.Morada = form.Morada;
            compradorAtualizar.Localidade = form.Localidade;
            compradorAtualizar.CodigoPostal = form.CodigoPostal;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Perfil atualizado com sucesso!";
            return RedirectToAction("Index");
        }
    }
}
