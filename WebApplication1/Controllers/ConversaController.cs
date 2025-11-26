using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using WebApplication1.Services;
using WebApplication1.Helpers;
using WebApplication1.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pela gestão de conversas e mensagens
    /// </summary>
    [Authorize]
    public class ConversaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public ConversaController(ApplicationDbContext context, IEmailService emailService, UserManager<ApplicationUser> userManager, IServiceScopeFactory serviceScopeFactory)
        {
            _context = context;
            _emailService = emailService;
            _userManager = userManager;
            _serviceScopeFactory = serviceScopeFactory;
        }

        /// <summary>
        /// Inicia ou retorna uma conversa existente entre comprador e vendedor sobre um anúncio
        /// </summary>
        /// <param name="anuncioId">ID do anúncio (opcional se conversaId for fornecido)</param>
        /// <param name="conversaId">ID da conversa (opcional, usado quando se abre uma conversa existente)</param>
        /// <param name="propostaId">ID da proposta (opcional)</param>
        /// <returns>View da conversa</returns>
        [HttpGet]
        public async Task<IActionResult> Iniciar(int? anuncioId = null, int? conversaId = null, int? propostaId = null)
        {
            var userId = UserHelper.GetUserId(User);
            ViewBag.UserId = userId; // Passar userId para a view
            var tipoUtilizador = User.IsInRole("Vendedor") ? "Vendedor" : 
                                 User.IsInRole("Comprador") ? "Comprador" : 
                                 User.IsInRole("Admin") ? "Admin" : "";

            Conversa? conversa = null;

            // Se conversaId foi fornecido, carregar a conversa diretamente
            if (conversaId.HasValue)
            {
                conversa = await _context.Conversas
                    .Include(c => c.Anuncio)
                        .ThenInclude(a => a.Modelo)
                            .ThenInclude(m => m.Marca)
                    .Include(c => c.Anuncio)
                        .ThenInclude(a => a.Vendedor)
                    .Include(c => c.Comprador)
                    .Include(c => c.Vendedor)
                    .FirstOrDefaultAsync(c => c.ConversaId == conversaId.Value);

                if (conversa == null)
                {
                    return NotFound("Conversa não encontrada.");
                }

                // Verificar se o utilizador tem permissão para ver esta conversa
                if (conversa.CompradorId != userId && conversa.VendedorId != userId)
                {
                    return Forbid("Não tem permissão para ver esta conversa.");
                }

                // Verificar se os utilizadores ainda existem
                var compradorExiste = await _userManager.FindByIdAsync(conversa.CompradorId) != null;
                var vendedorExiste = await _userManager.FindByIdAsync(conversa.VendedorId) != null;
                
                ViewBag.CompradorExiste = compradorExiste;
                ViewBag.VendedorExiste = vendedorExiste;

                // Carregar mensagens
                var mensagensConversa = await _context.Mensagems
                    .Include(m => m.Remetente)
                    .Include(m => m.Destinatario)
                    .Include(m => m.Proposta)
                    .Where(m => m.ConversaId == conversa.ConversaId)
                    .OrderBy(m => m.DataEnvio)
                    .ToListAsync();

                // Carregar propostas relacionadas
                var propostasRelacionadasConversa = await _context.Proposta
                    .Include(p => p.Comprador)
                    .Where(p => p.AnuncioId == conversa.AnuncioId && 
                               p.CompradorId == conversa.CompradorId)
                    .OrderByDescending(p => p.DataProposta)
                    .ToListAsync();

                var propostaAtivaConversa = propostasRelacionadasConversa.FirstOrDefault(p => p.EstadoProposta == "Pendente");

                // Marcar mensagens como lidas
                var mensagensNaoLidasConversa = mensagensConversa.Where(m => m.DestinatarioId == userId && m.Lida == false).ToList();
                foreach (var msg in mensagensNaoLidasConversa)
                {
                    msg.Lida = true;
                }
                await _context.SaveChangesAsync();

                var viewModelConversa = new ConversaViewModel
                {
                    Conversa = conversa,
                    Mensagens = mensagensConversa,
                    PropostaId = propostaId,
                    Propostas = propostasRelacionadasConversa,
                    PropostaAtiva = propostaAtivaConversa
                };

                return View(viewModelConversa);
            }

            // Se não tem conversaId, precisa de anuncioId
            if (!anuncioId.HasValue)
            {
                return BadRequest("É necessário fornecer o ID do anúncio ou da conversa.");
            }

            var anuncio = await _context.Anuncios
                .Include(a => a.Vendedor)
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .FirstOrDefaultAsync(a => a.AnuncioId == anuncioId.Value);

            if (anuncio == null)
            {
                return NotFound("Anúncio não encontrado.");
            }

            if (tipoUtilizador == "Comprador")
            {
                // Comprador iniciando conversa
                conversa = await _context.Conversas
                    .FirstOrDefaultAsync(c => c.AnuncioId == anuncioId.Value && 
                                             c.CompradorId == userId && 
                                             c.VendedorId == anuncio.VendedorId);

                if (conversa == null)
                {
                    // Criar nova conversa
                    conversa = new Conversa
                    {
                        AnuncioId = anuncioId.Value,
                        CompradorId = userId,
                        VendedorId = anuncio.VendedorId,
                        DataInicio = DateTime.UtcNow
                    };
                    _context.Conversas.Add(conversa);
                    await _context.SaveChangesAsync();
                }
            }
            else if (tipoUtilizador == "Vendedor")
            {
                // Vendedor acedendo à conversa
                // Primeiro, tentar encontrar conversa existente para este anúncio e vendedor
                conversa = await _context.Conversas
                    .Where(c => c.AnuncioId == anuncioId.Value && c.VendedorId == userId)
                    .FirstOrDefaultAsync();

                // Se não encontrou conversa e tem propostaId, criar nova conversa baseada na proposta
                if (conversa == null && propostaId.HasValue)
                {
                    var proposta = await _context.Proposta
                        .Include(p => p.Comprador)
                        .FirstOrDefaultAsync(p => p.PropostaId == propostaId.Value && p.AnuncioId == anuncioId.Value);

                    if (proposta != null)
                    {
                        conversa = await _context.Conversas
                            .FirstOrDefaultAsync(c => c.AnuncioId == anuncioId.Value && 
                                                     c.CompradorId == proposta.CompradorId && 
                                                     c.VendedorId == userId);

                        if (conversa == null)
                        {
                            conversa = new Conversa
                            {
                                AnuncioId = anuncioId.Value,
                                CompradorId = proposta.CompradorId,
                                VendedorId = userId,
                                DataInicio = DateTime.UtcNow
                            };
                            _context.Conversas.Add(conversa);
                            await _context.SaveChangesAsync();
                        }
                    }
                }
                
                // Se ainda não encontrou conversa e não tem propostaId, verificar se há alguma conversa para este anúncio
                // (pode ter sido criada pelo comprador)
                if (conversa == null)
                {
                    conversa = await _context.Conversas
                        .Where(c => c.AnuncioId == anuncioId.Value && c.VendedorId == userId)
                        .OrderByDescending(c => c.DataInicio)
                        .FirstOrDefaultAsync();
                }
            }

            if (conversa == null)
            {
                return BadRequest("Não foi possível criar ou encontrar a conversa.");
            }

            // Carregar conversa com relacionamentos
            conversa = await _context.Conversas
                .Include(c => c.Anuncio)
                    .ThenInclude(a => a.Modelo)
                        .ThenInclude(m => m.Marca)
                .Include(c => c.Comprador)
                .Include(c => c.Vendedor)
                .FirstOrDefaultAsync(c => c.ConversaId == conversa.ConversaId);

            if (conversa == null)
            {
                return NotFound("Conversa não encontrada.");
            }

            // Carregar mensagens
            var mensagens = await _context.Mensagems
                .Include(m => m.Remetente)
                .Include(m => m.Destinatario)
                .Include(m => m.Proposta)
                .Where(m => m.ConversaId == conversa.ConversaId)
                .OrderBy(m => m.DataEnvio)
                .ToListAsync();

            // Carregar propostas relacionadas
            var propostasRelacionadas = await _context.Proposta
                .Include(p => p.Comprador)
                .Where(p => p.AnuncioId == conversa.AnuncioId && 
                           p.CompradorId == conversa.CompradorId)
                .OrderByDescending(p => p.DataProposta)
                .ToListAsync();

            var propostaAtiva = propostasRelacionadas.FirstOrDefault(p => p.EstadoProposta == "Pendente");

            // Marcar mensagens como lidas
            var mensagensNaoLidas = mensagens.Where(m => m.DestinatarioId == userId && m.Lida == false).ToList();
            foreach (var msg in mensagensNaoLidas)
            {
                msg.Lida = true;
            }
            await _context.SaveChangesAsync();

            var viewModel = new ConversaViewModel
            {
                Conversa = conversa,
                Mensagens = mensagens,
                PropostaId = propostaId,
                Propostas = propostasRelacionadas,
                PropostaAtiva = propostaAtiva
            };

            return View(viewModel);
        }

        /// <summary>
        /// Envia uma mensagem na conversa
        /// </summary>
        /// <param name="conversaId">ID da conversa</param>
        /// <param name="mensagem">Conteúdo da mensagem</param>
        /// <returns>JSON com resultado</returns>
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> EnviarMensagem(int? conversaId, string? mensagem)
        {
            // Validar parâmetros
            if (!conversaId.HasValue || conversaId.Value <= 0)
            {
                return Json(new { success = false, message = "ID da conversa inválido ou não fornecido." });
            }

            if (string.IsNullOrWhiteSpace(mensagem))
            {
                return Json(new { success = false, message = "A mensagem não pode estar vazia." });
            }

            var userId = UserHelper.GetUserId(User);
            
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Utilizador não autenticado. Por favor, faça login novamente." });
            }

            var conversa = await _context.Conversas
                .Include(c => c.Anuncio)
                .Include(c => c.Comprador)
                .Include(c => c.Vendedor)
                .FirstOrDefaultAsync(c => c.ConversaId == conversaId.Value);

            if (conversa == null)
            {
                return Json(new { success = false, message = "Conversa não encontrada." });
            }

            // Verificar se o utilizador faz parte da conversa
            if (conversa.CompradorId != userId && conversa.VendedorId != userId)
            {
                return Json(new { success = false, message = "Não tem permissão para enviar mensagens nesta conversa." });
            }

            // Determinar destinatário
            var destinatarioId = conversa.CompradorId == userId ? conversa.VendedorId : conversa.CompradorId;

            var novaMensagem = new Mensagem
            {
                ConversaId = conversaId.Value,
                RemetenteId = userId,
                DestinatarioId = destinatarioId,
                Conteudo = mensagem.Trim(),
                DataEnvio = DateTime.UtcNow,
                Lida = false
            };

            _context.Mensagems.Add(novaMensagem);
            await _context.SaveChangesAsync();

            // Obter dados do remetente (já temos na conversa)
            var remetenteNome = conversa.CompradorId == userId 
                ? (conversa.Comprador?.NomeCompleto ?? User.Identity?.Name ?? "Utilizador")
                : (conversa.Vendedor?.NomeCompleto ?? User.Identity?.Name ?? "Utilizador");

            // Enviar email de forma assíncrona (não bloqueia a resposta)
            // Guardar dados necessários antes de criar o Task
            var tituloAnuncio = conversa.Anuncio?.Titulo ?? "Anúncio";
            var conversaIdParaEmail = conversa.ConversaId;
            var conteudoMensagem = novaMensagem.Conteudo;
            var isComprador = conversa.CompradorId == userId;
            
            _ = Task.Run(async () =>
            {
                // Criar novo contexto dentro do Task.Run
                using (var scope = _serviceScopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    
                    try
                    {
                        string? emailDestinatario = null;
                        string nomeDestinatario = "";
                        
                        if (isComprador)
                        {
                            // Remetente é comprador, destinatário é vendedor
                            var vendedor = await context.Vendedors
                                .Include(v => v.VendedorNavigation)
                                .FirstOrDefaultAsync(v => v.VendedorId == destinatarioId);
                            emailDestinatario = vendedor?.VendedorNavigation?.Email;
                            nomeDestinatario = vendedor?.NomeCompleto ?? vendedor?.VendedorNavigation?.UserName ?? "Vendedor";
                        }
                        else
                        {
                            // Remetente é vendedor, destinatário é comprador
                            var comprador = await context.Compradors
                                .Include(c => c.CompradorNavigation)
                                .FirstOrDefaultAsync(c => c.CompradorId == destinatarioId);
                            emailDestinatario = comprador?.CompradorNavigation?.Email;
                            nomeDestinatario = comprador?.NomeCompleto ?? comprador?.CompradorNavigation?.UserName ?? "Comprador";
                        }

                        if (!string.IsNullOrEmpty(emailDestinatario))
                        {
                            await emailService.EnviarNotificacaoNovaMensagemAsync(
                                emailDestinatario,
                                nomeDestinatario,
                                remetenteNome,
                                conteudoMensagem,
                                tituloAnuncio,
                                conversaIdParaEmail
                            );
                        }
                    }
                    catch (Exception)
                    {
                        // Se falhar ao enviar email, continua mesmo assim
                    }
                }
            });

            return Json(new 
            { 
                success = true, 
                message = "Mensagem enviada com sucesso!",
                mensagem = new
                {
                    id = novaMensagem.MensagemId,
                    conteudo = novaMensagem.Conteudo,
                    dataEnvio = novaMensagem.DataEnvio?.ToString("dd/MM/yyyy HH:mm"),
                    remetenteNome = remetenteNome
                }
            });
        }

        /// <summary>
        /// Lista todas as conversas do utilizador logado
        /// </summary>
        /// <returns>View com lista de conversas</returns>
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var userId = UserHelper.GetUserId(User);
            ViewBag.UserId = userId; // Passar userId para a view
            var tipoUtilizador = User.IsInRole("Vendedor") ? "Vendedor" : 
                                 User.IsInRole("Comprador") ? "Comprador" : 
                                 User.IsInRole("Admin") ? "Admin" : "";

            List<Conversa> conversas;

            if (tipoUtilizador == "Comprador")
            {
                conversas = await _context.Conversas
                    .Include(c => c.Anuncio)
                        .ThenInclude(a => a.Modelo)
                            .ThenInclude(m => m.Marca)
                    .Include(c => c.Vendedor)
                    .Include(c => c.Mensagems)
                    .Where(c => c.CompradorId == userId)
                    .OrderByDescending(c => c.Mensagems.OrderByDescending(m => m.DataEnvio).FirstOrDefault() != null 
                        ? c.Mensagems.OrderByDescending(m => m.DataEnvio).FirstOrDefault()!.DataEnvio 
                        : c.DataInicio)
                    .ToListAsync();
            }
            else if (tipoUtilizador == "Vendedor")
            {
                conversas = await _context.Conversas
                    .Include(c => c.Anuncio)
                        .ThenInclude(a => a.Modelo)
                            .ThenInclude(m => m.Marca)
                    .Include(c => c.Comprador)
                    .Include(c => c.Mensagems)
                    .Where(c => c.VendedorId == userId)
                    .OrderByDescending(c => c.Mensagems.OrderByDescending(m => m.DataEnvio).FirstOrDefault() != null 
                        ? c.Mensagems.OrderByDescending(m => m.DataEnvio).FirstOrDefault()!.DataEnvio 
                        : c.DataInicio)
                    .ToListAsync();
            }
            else
            {
                return Forbid();
            }

            // Verificar quais utilizadores ainda existem
            var utilizadoresExistem = new Dictionary<string, bool>();
            foreach (var conversa in conversas)
            {
                if (!utilizadoresExistem.ContainsKey(conversa.CompradorId))
                {
                    var compradorExiste = await _userManager.FindByIdAsync(conversa.CompradorId) != null;
                    utilizadoresExistem[conversa.CompradorId] = compradorExiste;
                }
                if (!utilizadoresExistem.ContainsKey(conversa.VendedorId))
                {
                    var vendedorExiste = await _userManager.FindByIdAsync(conversa.VendedorId) != null;
                    utilizadoresExistem[conversa.VendedorId] = vendedorExiste;
                }
            }
            ViewBag.UtilizadoresExistem = utilizadoresExistem;

            return View(conversas);
        }

        /// <summary>
        /// Obtém as mensagens de uma conversa (para atualização via AJAX)
        /// </summary>
        /// <param name="conversaId">ID da conversa</param>
        /// <returns>JSON com lista de mensagens</returns>
        [HttpGet]
        public async Task<IActionResult> ObterMensagens(int conversaId)
        {
            var userId = UserHelper.GetUserId(User);

            var conversa = await _context.Conversas
                .FirstOrDefaultAsync(c => c.ConversaId == conversaId);

            if (conversa == null || (conversa.CompradorId != userId && conversa.VendedorId != userId))
            {
                return Json(new { success = false, message = "Conversa não encontrada." });
            }

            var mensagens = await _context.Mensagems
                .Include(m => m.Remetente)
                .Where(m => m.ConversaId == conversaId)
                .OrderBy(m => m.DataEnvio)
                .Select(m => new
                {
                    id = m.MensagemId,
                    conteudo = m.Conteudo,
                    dataEnvio = m.DataEnvio.HasValue ? m.DataEnvio.Value.ToString("dd/MM/yyyy HH:mm") : "",
                    remetenteId = m.RemetenteId,
                    remetenteNome = m.Remetente.UserName ?? m.Remetente.Email,
                    isMinhaMensagem = m.RemetenteId == userId
                })
                .ToListAsync();

            // Marcar mensagens como lidas
            var mensagensNaoLidas = await _context.Mensagems
                .Where(m => m.ConversaId == conversaId && m.DestinatarioId == userId && m.Lida == false)
                .ToListAsync();

            foreach (var msg in mensagensNaoLidas)
            {
                msg.Lida = true;
            }
            await _context.SaveChangesAsync();

            return Json(new { success = true, mensagens = mensagens });
        }
    }
}

