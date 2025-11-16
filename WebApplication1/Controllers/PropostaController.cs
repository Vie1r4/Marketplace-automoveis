using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pela gestão de propostas do comprador
    /// </summary>
    [Authorize(Policy = "ApenasCompradores")]
    public class PropostaController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public PropostaController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Exibe o formulário para criar uma proposta
        /// </summary>
        /// <param name="anuncioId">ID do anúncio</param>
        /// <returns>View com formulário de proposta</returns>
        [HttpGet]
        public async Task<IActionResult> Criar(int anuncioId)
        {
            var anuncio = await _context.Anuncios
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .FirstOrDefaultAsync(a => a.AnuncioId == anuncioId);

            if (anuncio == null)
            {
                return NotFound("Anúncio não encontrado.");
            }

            var compradorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Verificar se o comprador já tem uma proposta PENDENTE para este anúncio
            var propostaExistente = await _context.Proposta
                .FirstOrDefaultAsync(p => p.CompradorId == compradorId && 
                                         p.AnuncioId == anuncioId && 
                                         p.EstadoProposta == "Pendente");

            if (propostaExistente != null)
            {
                TempData["InfoMessage"] = "Já tem uma proposta pendente para este anúncio.";
                return RedirectToAction("Details", "Anuncio", new { id = anuncioId });
            }

            var viewModel = new CriarPropostaViewModel
            {
                AnuncioId = anuncio.AnuncioId,
                AnuncioTitulo = anuncio.Titulo,
                PrecoAnuncio = anuncio.Preco,
                ValorProposta = anuncio.Preco // Valor inicial igual ao preço do anúncio
            };

            return View(viewModel);
        }

        /// <summary>
        /// Processa o formulário de criação de proposta
        /// </summary>
        /// <param name="viewModel">Dados da proposta</param>
        /// <returns>Redireciona para o perfil ou retorna a view com erros</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Criar(CriarPropostaViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                var anuncio = await _context.Anuncios
                    .Include(a => a.Modelo)
                        .ThenInclude(m => m.Marca)
                    .FirstOrDefaultAsync(a => a.AnuncioId == viewModel.AnuncioId);

                if (anuncio != null)
                {
                    viewModel.AnuncioTitulo = anuncio.Titulo;
                    viewModel.PrecoAnuncio = anuncio.Preco;
                }

                return View(viewModel);
            }

            var compradorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Verificar se o anúncio ainda existe
            var anuncioVerificar = await _context.Anuncios.FindAsync(viewModel.AnuncioId);
            if (anuncioVerificar == null)
            {
                ModelState.AddModelError("", "Anúncio não encontrado.");
                return View(viewModel);
            }

            // Verificar se já tem proposta pendente
            var propostaExistente = await _context.Proposta
                .FirstOrDefaultAsync(p => p.CompradorId == compradorId && 
                                         p.AnuncioId == viewModel.AnuncioId && 
                                         p.EstadoProposta == "Pendente");

            if (propostaExistente != null)
            {
                TempData["InfoMessage"] = "Já tem uma proposta pendente para este anúncio.";
                return RedirectToAction("Details", "Anuncio", new { id = viewModel.AnuncioId });
            }

            // Criar a proposta
            var proposta = new Propostum
            {
                AnuncioId = viewModel.AnuncioId,
                CompradorId = compradorId,
                ValorProposta = viewModel.ValorProposta,
                Mensagem = viewModel.Mensagem,
                DataProposta = DateTime.UtcNow,
                EstadoProposta = "Pendente"
            };

            _context.Proposta.Add(proposta);
            await _context.SaveChangesAsync();

            // Criar conversa automaticamente quando uma proposta é feita
            var anuncioCompleto = await _context.Anuncios
                .Include(a => a.Vendedor)
                .FirstOrDefaultAsync(a => a.AnuncioId == viewModel.AnuncioId);

            if (anuncioCompleto != null)
            {
                var conversaExistente = await _context.Conversas
                    .FirstOrDefaultAsync(c => c.AnuncioId == viewModel.AnuncioId && 
                                             c.CompradorId == compradorId && 
                                             c.VendedorId == anuncioCompleto.VendedorId);

                if (conversaExistente == null)
                {
                    var novaConversa = new Conversa
                    {
                        AnuncioId = viewModel.AnuncioId,
                        CompradorId = compradorId,
                        VendedorId = anuncioCompleto.VendedorId,
                        DataInicio = DateTime.UtcNow
                    };
                    _context.Conversas.Add(novaConversa);
                    await _context.SaveChangesAsync();
                }
            }

            TempData["SuccessMessage"] = "Proposta enviada com sucesso! O vendedor será notificado.";
            return RedirectToAction("Index", "Comprador");
        }

        /// <summary>
        /// Cancela uma proposta pendente
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>Redireciona para o perfil</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int propostaId)
        {
            var compradorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var proposta = await _context.Proposta
                .FirstOrDefaultAsync(p => p.PropostaId == propostaId && p.CompradorId == compradorId);

            if (proposta == null)
            {
                TempData["ErrorMessage"] = "Proposta não encontrada.";
                return RedirectToAction("Index", "Comprador");
            }

            if (proposta.EstadoProposta != "Pendente")
            {
                TempData["ErrorMessage"] = "Apenas propostas pendentes podem ser canceladas.";
                return RedirectToAction("Index", "Comprador");
            }

            proposta.EstadoProposta = "Cancelada";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Proposta cancelada com sucesso.";
            return RedirectToAction("Index", "Comprador");
        }

        /// <summary>
        /// Visualiza os detalhes de uma proposta
        /// </summary>
        /// <param name="id">ID da proposta</param>
        /// <returns>View com detalhes da proposta</returns>
        [HttpGet]
        public async Task<IActionResult> Detalhes(int id)
        {
            var compradorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var proposta = await _context.Proposta
                .Include(p => p.Anuncio)
                    .ThenInclude(a => a.Modelo)
                        .ThenInclude(m => m.Marca)
                .Include(p => p.Anuncio)
                    .ThenInclude(a => a.ImagemAnuncios)
                .FirstOrDefaultAsync(p => p.PropostaId == id && p.CompradorId == compradorId);

            if (proposta == null)
            {
                return NotFound();
            }

            return View(proposta);
        }
    }

    /// <summary>
    /// Controller para gestão de propostas pelo vendedor
    /// </summary>
    [Authorize(Policy = "ApenasVendedores")]
    public class PropostaVendedorController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public PropostaVendedorController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Aceita uma proposta recebida
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>JSON com resultado</returns>
        [HttpPost]
        public async Task<IActionResult> Aceitar(int propostaId)
        {
            var vendedorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var proposta = await _context.Proposta
                .Include(p => p.Anuncio)
                .FirstOrDefaultAsync(p => p.PropostaId == propostaId && p.Anuncio.VendedorId == vendedorId);

            if (proposta == null)
            {
                return Json(new { success = false, message = "Proposta não encontrada." });
            }

            if (proposta.EstadoProposta != "Pendente")
            {
                return Json(new { success = false, message = "Esta proposta já foi processada." });
            }

            // Aceitar a proposta
            proposta.EstadoProposta = "Aceite";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Proposta aceite com sucesso!" });
        }

        /// <summary>
        /// Recusa uma proposta recebida
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>JSON com resultado</returns>
        [HttpPost]
        public async Task<IActionResult> Recusar(int propostaId)
        {
            var vendedorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var proposta = await _context.Proposta
                .Include(p => p.Anuncio)
                .FirstOrDefaultAsync(p => p.PropostaId == propostaId && p.Anuncio.VendedorId == vendedorId);

            if (proposta == null)
            {
                return Json(new { success = false, message = "Proposta não encontrada." });
            }

            if (proposta.EstadoProposta != "Pendente")
            {
                return Json(new { success = false, message = "Esta proposta já foi processada." });
            }

            // Recusar a proposta
            proposta.EstadoProposta = "Recusada";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Proposta recusada." });
        }
    }
}
