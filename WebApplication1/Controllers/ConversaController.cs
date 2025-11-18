using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pela gestão de conversas e mensagens
    /// </summary>
    [Authorize]
    public class ConversaController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public ConversaController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Inicia ou retorna uma conversa existente entre comprador e vendedor sobre um anúncio
        /// </summary>
        /// <param name="anuncioId">ID do anúncio</param>
        /// <param name="propostaId">ID da proposta (opcional)</param>
        /// <returns>View da conversa</returns>
        [HttpGet]
        public async Task<IActionResult> Iniciar(int anuncioId, int? propostaId = null)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var tipoUtilizador = User.FindFirstValue("TipoUtilizador");

            var anuncio = await _context.Anuncios
                .Include(a => a.Vendedor)
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .FirstOrDefaultAsync(a => a.AnuncioId == anuncioId);

            if (anuncio == null)
            {
                return NotFound("Anúncio não encontrado.");
            }

            Conversa? conversa = null;

            if (tipoUtilizador == "Comprador")
            {
                // Comprador iniciando conversa
                conversa = await _context.Conversas
                    .FirstOrDefaultAsync(c => c.AnuncioId == anuncioId && 
                                             c.CompradorId == userId && 
                                             c.VendedorId == anuncio.VendedorId);

                if (conversa == null)
                {
                    // Criar nova conversa
                    conversa = new Conversa
                    {
                        AnuncioId = anuncioId,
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
                if (propostaId.HasValue)
                {
                    var proposta = await _context.Proposta
                        .Include(p => p.Comprador)
                        .FirstOrDefaultAsync(p => p.PropostaId == propostaId.Value && p.AnuncioId == anuncioId);

                    if (proposta == null)
                    {
                        return NotFound("Proposta não encontrada.");
                    }

                    conversa = await _context.Conversas
                        .FirstOrDefaultAsync(c => c.AnuncioId == anuncioId && 
                                                 c.CompradorId == proposta.CompradorId && 
                                                 c.VendedorId == userId);

                    if (conversa == null)
                    {
                        conversa = new Conversa
                        {
                            AnuncioId = anuncioId,
                            CompradorId = proposta.CompradorId,
                            VendedorId = userId,
                            DataInicio = DateTime.UtcNow
                        };
                        _context.Conversas.Add(conversa);
                        await _context.SaveChangesAsync();
                    }
                }
                else
                {
                    return BadRequest("Para vendedores, é necessário especificar uma proposta.");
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
                .Where(m => m.ConversaId == conversa.ConversaId)
                .OrderBy(m => m.DataEnvio)
                .ToListAsync();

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
                PropostaId = propostaId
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
        public async Task<IActionResult> EnviarMensagem(int conversaId, string mensagem)
        {
            if (string.IsNullOrWhiteSpace(mensagem))
            {
                return Json(new { success = false, message = "A mensagem não pode estar vazia." });
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var conversa = await _context.Conversas
                .FirstOrDefaultAsync(c => c.ConversaId == conversaId);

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
                ConversaId = conversaId,
                RemetenteId = userId,
                DestinatarioId = destinatarioId,
                Conteudo = mensagem.Trim(),
                DataEnvio = DateTime.UtcNow,
                Lida = false
            };

            _context.Mensagems.Add(novaMensagem);
            await _context.SaveChangesAsync();

            // Carregar dados completos da mensagem
            var mensagemCompleta = await _context.Mensagems
                .Include(m => m.Remetente)
                .FirstOrDefaultAsync(m => m.MensagemId == novaMensagem.MensagemId);

            return Json(new 
            { 
                success = true, 
                message = "Mensagem enviada com sucesso!",
                mensagem = new
                {
                    id = mensagemCompleta!.MensagemId,
                    conteudo = mensagemCompleta.Conteudo,
                    dataEnvio = mensagemCompleta.DataEnvio?.ToString("dd/MM/yyyy HH:mm"),
                    remetenteNome = mensagemCompleta.Remetente.Username ?? mensagemCompleta.Remetente.Email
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
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var tipoUtilizador = User.FindFirstValue("TipoUtilizador");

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
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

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
                    remetenteNome = m.Remetente.Username ?? m.Remetente.Email,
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

