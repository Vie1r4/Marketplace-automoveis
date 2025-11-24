using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using System.Globalization;
using WebApplication1.Services;
using WebApplication1.Helpers;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pela gestão de propostas do comprador
    /// </summary>
    [Authorize(Policy = "ApenasCompradores")]
    public class PropostaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILoggingService _loggingService;

        public PropostaController(ApplicationDbContext context, IEmailService emailService, ILoggingService loggingService)
        {
            _context = context;
            _emailService = emailService;
            _loggingService = loggingService;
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

            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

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

            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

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

            // Registrar ação no log
            await _loggingService.LogActionAsync(compradorId, "Criar Proposta", $"Proposta criada: {proposta.ValorProposta:C} para anúncio ID {viewModel.AnuncioId}");

            Conversa? conversa = null;

            // Criar conversa automaticamente quando uma proposta é feita
            var anuncioCompleto = await _context.Anuncios
                .Include(a => a.Vendedor)
                    .ThenInclude(v => v.VendedorNavigation)
                .Include(a => a.Proposta)
                    .ThenInclude(p => p.Comprador)
                        .ThenInclude(c => c.CompradorNavigation)
                .FirstOrDefaultAsync(a => a.AnuncioId == viewModel.AnuncioId);

            // Buscar dados do comprador para notificação
            var comprador = await _context.Compradors
                .Include(c => c.CompradorNavigation)
                .FirstOrDefaultAsync(c => c.CompradorId == compradorId);

            if (anuncioCompleto != null && comprador != null)
            {
                var conversaExistente = await _context.Conversas
                    .FirstOrDefaultAsync(c => c.AnuncioId == viewModel.AnuncioId && 
                                             c.CompradorId == compradorId && 
                                             c.VendedorId == anuncioCompleto.VendedorId);

                if (conversaExistente == null)
                {
                    conversa = new Conversa
                    {
                        AnuncioId = viewModel.AnuncioId,
                        CompradorId = compradorId,
                        VendedorId = anuncioCompleto.VendedorId,
                        DataInicio = DateTime.UtcNow
                    };
                    _context.Conversas.Add(conversa);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    conversa = conversaExistente;
                }

                // Criar mensagem automática sobre a proposta
                try
                {
                    var mensagemProposta = new Mensagem
                    {
                        ConversaId = conversa.ConversaId,
                        RemetenteId = compradorId,
                        DestinatarioId = anuncioCompleto.VendedorId,
                        PropostaId = proposta.PropostaId,
                        Conteudo = $"Fiz uma proposta de {proposta.ValorProposta.ToString("C", new CultureInfo("pt-PT"))}" + 
                                   (!string.IsNullOrEmpty(proposta.Mensagem) ? $": {proposta.Mensagem}" : ""),
                        DataEnvio = DateTime.UtcNow,
                        Lida = false
                    };
                    _context.Mensagems.Add(mensagemProposta);
                    await _context.SaveChangesAsync();
                }
                catch (Exception)
                {
                    // Se falhar ao criar mensagem, continua mesmo assim - a proposta já foi criada
                }

                // Enviar notificação por email ao vendedor
                try
                {
                    var vendedor = anuncioCompleto.Vendedor;
                    if (vendedor?.VendedorNavigation != null && !string.IsNullOrEmpty(vendedor.VendedorNavigation.Email))
                    {
                        await _emailService.EnviarNotificacaoNovaPropostaAsync(
                            vendedor.VendedorNavigation.Email,
                            vendedor.NomeCompleto,
                            comprador.NomeCompleto,
                            proposta.ValorProposta,
                            anuncioCompleto.Titulo,
                            anuncioCompleto.AnuncioId
                        );
                    }
                }
                catch (Exception)
                {
                    // Se falhar ao enviar email, continua mesmo assim - não bloqueia a operação
                }
            }

            TempData["SuccessMessage"] = "Proposta enviada com sucesso! O vendedor será notificado.";
            
            if (conversa != null)
            {
                return RedirectToAction("Iniciar", "Conversa", new { conversaId = conversa.ConversaId });
            }
            
            return RedirectToAction("Index", "Comprador");
        }

        /// <summary>
        /// Cancela uma proposta pendente
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>JSON ou redireciona para o perfil</returns>
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Cancelar(int propostaId)
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var proposta = await _context.Proposta
                .FirstOrDefaultAsync(p => p.PropostaId == propostaId && p.CompradorId == compradorId);

            if (proposta == null)
            {
                // Se for requisição AJAX, retorna JSON
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, message = "Proposta não encontrada." });
                }
                TempData["ErrorMessage"] = "Proposta não encontrada.";
                return RedirectToAction("Index", "Comprador");
            }

            if (proposta.EstadoProposta != "Pendente")
            {
                // Se for requisição AJAX, retorna JSON
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, message = "Apenas propostas pendentes podem ser canceladas." });
                }
                TempData["ErrorMessage"] = "Apenas propostas pendentes podem ser canceladas.";
                return RedirectToAction("Index", "Comprador");
            }

            proposta.EstadoProposta = "Cancelada";
            await _context.SaveChangesAsync();

            // Se for requisição AJAX, retorna JSON
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, message = "Proposta cancelada com sucesso." });
            }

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
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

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
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILoggingService _loggingService;

        public PropostaVendedorController(
            ApplicationDbContext context,
            IEmailService emailService,
            ILoggingService loggingService)
        {
            _context = context;
            _emailService = emailService;
            _loggingService = loggingService;
        }

        /// <summary>
        /// Aceita uma proposta recebida
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>JSON com resultado</returns>
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Aceitar(int propostaId)
        {
            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var proposta = await _context.Proposta
                .Include(p => p.Anuncio)
                .Include(p => p.Comprador)
                    .ThenInclude(c => c.CompradorNavigation)
                .FirstOrDefaultAsync(p => p.PropostaId == propostaId && p.Anuncio.VendedorId == vendedorId);

            if (proposta == null)
            {
                return Json(new { success = false, message = "Proposta não encontrada." });
            }

            if (proposta.EstadoProposta != "Pendente")
            {
                return Json(new { success = false, message = "Esta proposta já foi processada." });
            }

            // Buscar dados do vendedor
            var vendedor = await _context.Vendedors
                .Include(v => v.VendedorNavigation)
                .FirstOrDefaultAsync(v => v.VendedorId == vendedorId);

            // Aceitar a proposta
            proposta.EstadoProposta = "Aceite";
            await _context.SaveChangesAsync();

            // Registrar ação no log
            await _loggingService.LogActionAsync(vendedorId, "Aceitar Proposta", $"Proposta aceite: {proposta.ValorProposta:C} para anúncio ID {proposta.AnuncioId}");

            // Criar mensagem automática sobre a aceitação
            var conversa = await _context.Conversas
                .FirstOrDefaultAsync(c => c.AnuncioId == proposta.AnuncioId && 
                                         c.CompradorId == proposta.CompradorId && 
                                         c.VendedorId == vendedorId);

            if (conversa != null)
            {
                var mensagemAceite = new Mensagem
                {
                    ConversaId = conversa.ConversaId,
                    RemetenteId = vendedorId,
                    DestinatarioId = proposta.CompradorId,
                    PropostaId = proposta.PropostaId,
                    Conteudo = $"✅ Proposta de {proposta.ValorProposta.ToString("C", new CultureInfo("pt-PT"))} foi ACEITE!",
                    DataEnvio = DateTime.UtcNow,
                    Lida = false
                };
                _context.Mensagems.Add(mensagemAceite);
                await _context.SaveChangesAsync();
            }

            // Enviar notificação por email ao comprador
            try
            {
                if (proposta.Comprador?.CompradorNavigation != null && 
                    vendedor != null && 
                    !string.IsNullOrEmpty(proposta.Comprador.CompradorNavigation.Email))
                {
                    await _emailService.EnviarNotificacaoPropostaAceiteAsync(
                        proposta.Comprador.CompradorNavigation.Email,
                        proposta.Comprador.NomeCompleto,
                        vendedor.NomeCompleto,
                        proposta.ValorProposta,
                        proposta.Anuncio.Titulo,
                        proposta.AnuncioId
                    );
                }
            }
            catch (Exception)
            {
                // Se falhar ao enviar email, continua mesmo assim - não bloqueia a operação
            }

            return Json(new { success = true, message = "Proposta aceite com sucesso!" });
        }

        /// <summary>
        /// Recusa uma proposta recebida
        /// </summary>
        /// <param name="propostaId">ID da proposta</param>
        /// <returns>JSON com resultado</returns>
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Recusar(int propostaId)
        {
            try
            {
                var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

                var proposta = await _context.Proposta
                    .Include(p => p.Anuncio)
                    .Include(p => p.Comprador)
                        .ThenInclude(c => c.CompradorNavigation)
                    .FirstOrDefaultAsync(p => p.PropostaId == propostaId);

                if (proposta == null)
                {
                    return Json(new { success = false, message = "Proposta não encontrada." });
                }

                if (proposta.Anuncio == null)
                {
                    return Json(new { success = false, message = "Anúncio associado à proposta não encontrado." });
                }

                if (proposta.Anuncio.VendedorId != vendedorId)
                {
                    return Json(new { success = false, message = "Não tem permissão para recusar esta proposta." });
                }

                if (proposta.EstadoProposta != "Pendente")
                {
                    return Json(new { success = false, message = "Esta proposta já foi processada." });
                }

                // Buscar dados do vendedor
                var vendedor = await _context.Vendedors
                    .Include(v => v.VendedorNavigation)
                    .FirstOrDefaultAsync(v => v.VendedorId == vendedorId);

                // Recusar a proposta
                proposta.EstadoProposta = "Recusada";
                await _context.SaveChangesAsync();

                // Registrar ação no log
                await _loggingService.LogActionAsync(vendedorId, "Recusar Proposta", $"Proposta recusada: {proposta.ValorProposta:C} para anúncio ID {proposta.AnuncioId}");

                // Criar mensagem automática sobre a recusa (se houver conversa)
                try
                {
                    var conversa = await _context.Conversas
                        .FirstOrDefaultAsync(c => c.AnuncioId == proposta.AnuncioId && 
                                                 c.CompradorId == proposta.CompradorId && 
                                                 c.VendedorId == vendedorId);

                    if (conversa != null)
                    {
                        var mensagemRecusa = new Mensagem
                        {
                            ConversaId = conversa.ConversaId,
                            RemetenteId = vendedorId,
                            DestinatarioId = proposta.CompradorId,
                            PropostaId = proposta.PropostaId,
                            Conteudo = $"❌ Proposta de {proposta.ValorProposta.ToString("C", new CultureInfo("pt-PT"))} foi RECUSADA.",
                            DataEnvio = DateTime.UtcNow,
                            Lida = false
                        };
                        _context.Mensagems.Add(mensagemRecusa);
                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception exMsg)
                {
                    // Se falhar ao criar mensagem, continua mesmo assim - a proposta já foi recusada
                    // Log do erro mas não bloqueia a operação
                    System.Diagnostics.Debug.WriteLine($"Erro ao criar mensagem de recusa: {exMsg.Message}");
                }

                // Enviar notificação por email ao comprador
                try
                {
                    if (proposta.Comprador?.CompradorNavigation != null && 
                        vendedor != null && 
                        !string.IsNullOrEmpty(proposta.Comprador.CompradorNavigation.Email))
                    {
                        await _emailService.EnviarNotificacaoPropostaRecusadaAsync(
                            proposta.Comprador.CompradorNavigation.Email,
                            proposta.Comprador.NomeCompleto,
                            vendedor.NomeCompleto,
                            proposta.ValorProposta,
                            proposta.Anuncio.Titulo,
                            proposta.AnuncioId
                        );
                    }
                }
                catch (Exception)
                {
                    // Se falhar ao enviar email, continua mesmo assim - não bloqueia a operação
                }

                return Json(new { success = true, message = "Proposta recusada." });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                // Capturar exceção específica do Entity Framework
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                return Json(new { success = false, message = $"Erro ao salvar alterações: {innerMessage}" });
            }
            catch (Exception ex)
            {
                // Capturar exceção interna se existir
                var errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += $" Detalhes: {ex.InnerException.Message}";
                }
                return Json(new { success = false, message = $"Erro ao recusar proposta: {errorMessage}" });
            }
        }
    }
}
