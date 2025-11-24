using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using Microsoft.AspNetCore.Authorization; // Para proteger as páginas
using System.Security.Claims; // Para encontrar o ID do utilizador logado
using System.Linq;
using WebApplication1.Services;
using WebApplication1.Helpers;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    [Authorize] // Exige login para todas as ações neste controlador
    public class AnuncioController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IEmailService _emailService;
        private readonly ILoggingService _loggingService;

        public AnuncioController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment, IEmailService emailService, ILoggingService loggingService)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _emailService = emailService;
            _loggingService = loggingService;
        }

        // --- 1. MOSTRAR O FORMULÁRIO DE CRIAÇÃO [GET] ---
        [HttpGet]
        [Authorize(Policy = "ApenasVendedores")] // <-- Apenas Vendedores podem criar
        public async Task<IActionResult> Create()
        {
            var viewModel = new AnuncioCreateViewModel
            {
                Marcas = new SelectList(await _context.Marcas.OrderBy(m => m.Nome).ToListAsync(), "MarcaId", "Nome"),
                Modelos = new SelectList(new List<Modelo>(), "ModeloId", "Nome"),
                TiposCombustivel = new SelectList(await _context.TipoCombustivels.ToListAsync(), "TipoCombustivelId", "Nome"),
                TiposCaixa = new SelectList(await _context.TipoCaixas.ToListAsync(), "TipoCaixaId", "Nome")
            };

            return View(viewModel);
        }

        // --- 2. RECEBER OS DADOS DO FORMULÁRIO [POST] ---
        [HttpPost]
        [Authorize(Policy = "ApenasVendedores")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AnuncioCreateViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await PopularDropdownsVM(viewModel);
                return View(viewModel);
            }

            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var marcaNome = await _context.Marcas.Where(m => m.MarcaId == viewModel.MarcaId).Select(m => m.Nome).FirstOrDefaultAsync();
            var modeloNome = await _context.Modelos.Where(m => m.ModeloId == viewModel.ModeloId).Select(m => m.Nome).FirstOrDefaultAsync();
            string tituloGerado = $"{marcaNome} {modeloNome} {viewModel.Ano}";

            var anuncio = new Anuncio
            {
                VendedorId = vendedorId,
                Titulo = tituloGerado,
                Descricao = viewModel.Descricao,
                Preco = viewModel.Preco,
                ModeloId = viewModel.ModeloId,
                Ano = viewModel.Ano,
                Quilometragem = viewModel.Quilometragem,
                TipoCombustivelId = viewModel.TipoCombustivelId,
                TipoCaixaId = viewModel.TipoCaixaId,
                Potencia = viewModel.Potencia,
                Cilindrada = viewModel.Cilindrada,
                Cor = viewModel.Cor,
                NumeroPortas = viewModel.NumeroPortas,
                EstadoVeiculo = viewModel.EstadoVeiculo,
                GarantiaMeses = viewModel.GarantiaMeses,
                AceitaRetoma = viewModel.AceitaRetoma,
                Versao = viewModel.Versao,
                Localizacao = viewModel.Localizacao,
                DataPublicacao = DateTime.UtcNow,
                EstadoAnuncio = "Ativo"
            };

            _context.Anuncios.Add(anuncio);
            await _context.SaveChangesAsync(); // Guardar para obter o AnuncioId

            // Processar imagens usando método helper unificado
            await ProcessarImagensAsync(anuncio.AnuncioId, viewModel.NovasImagens);

            // Enviar notificação por email ao vendedor sobre o status do anúncio
            try
            {
                var vendedor = await _context.Vendedors
                    .Include(v => v.VendedorNavigation)
                    .FirstOrDefaultAsync(v => v.VendedorId == vendedorId);

                if (vendedor?.VendedorNavigation != null && !string.IsNullOrEmpty(vendedor.VendedorNavigation.Email))
                {
                    await _emailService.EnviarNotificacaoStatusAnuncioAsync(
                        vendedor.VendedorNavigation.Email,
                        vendedor.NomeCompleto,
                        anuncio.Titulo,
                        anuncio.EstadoAnuncio,
                        anuncio.AnuncioId
                    );
                }
            }
            catch (Exception)
            {
                // Se falhar ao enviar email, continua mesmo assim - não bloqueia a operação
            }

            // Registrar ação no log
            await _loggingService.LogActionAsync(vendedorId, "Criar Anúncio", $"Anúncio criado: {anuncio.Titulo} (ID: {anuncio.AnuncioId})");

            TempData["SuccessMessage"] = "Anúncio criado com sucesso!";
            return RedirectToAction("Index", "Home");
        }

        // --- 3. MOSTRAR O FORMULÁRIO DE EDIÇÃO [GET] (COM A CORREÇÃO) ---
        [HttpGet]
        [Authorize(Policy = "ApenasVendedores")]
        public async Task<IActionResult> Edit(int id)
        {
            var anuncio = await _context.Anuncios
                .Include(a => a.ImagemAnuncios)
                .FirstOrDefaultAsync(a => a.AnuncioId == id);

            if (anuncio == null)
            {
                return NotFound();
            }

            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
            if (anuncio.VendedorId != vendedorId)
            {
                return Forbid(); // Não é o dono
            }

            var viewModel = new AnuncioCreateViewModel
            {
                AnuncioId = anuncio.AnuncioId,
                Descricao = anuncio.Descricao ?? string.Empty,
                Preco = anuncio.Preco,
                ModeloId = anuncio.ModeloId,
                Ano = anuncio.Ano,
                Quilometragem = anuncio.Quilometragem,
                TipoCombustivelId = anuncio.TipoCombustivelId,

                // --- A CORREÇÃO (int? para int?) ---
                TipoCaixaId = anuncio.TipoCaixaId,
                Potencia = anuncio.Potencia,
                Cilindrada = anuncio.Cilindrada,
                NumeroPortas = anuncio.NumeroPortas,

                // --- A CORREÇÃO (int? para int e bool? para bool) ---
                GarantiaMeses = anuncio.GarantiaMeses ?? 0,
                AceitaRetoma = anuncio.AceitaRetoma ?? false,

                Cor = anuncio.Cor,
                EstadoVeiculo = anuncio.EstadoVeiculo,
                Versao = anuncio.Versao,
                Localizacao = anuncio.Localizacao,
                ImagensExistentes = anuncio.ImagemAnuncios.OrderBy(i => i.Ordem).ToList()
            };

            var modelo = await _context.Modelos.FindAsync(viewModel.ModeloId);
            if (modelo != null)
            {
                viewModel.MarcaId = modelo.MarcaId;
            }

            await PopularDropdownsVM(viewModel);

            return View(viewModel);
        }

        // --- 4. RECEBER OS DADOS DO FORMULÁRIO DE EDIÇÃO [POST] ---
        [HttpPost]
        [Authorize(Policy = "ApenasVendedores")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AnuncioCreateViewModel viewModel)
        {
            // Remover validação para NovasImagens - campo totalmente opcional na edição
            ModelState.Remove(nameof(viewModel.NovasImagens));
            
            if (!ModelState.IsValid)
            {
                await PopularDropdownsVM(viewModel);
                viewModel.ImagensExistentes = await _context.ImagemAnuncios
                    .Where(i => i.AnuncioId == viewModel.AnuncioId).ToListAsync();
                return View(viewModel);
            }

            var anuncio = await _context.Anuncios
                .Include(a => a.ImagemAnuncios)
                .FirstOrDefaultAsync(a => a.AnuncioId == viewModel.AnuncioId);

            if (anuncio == null)
            {
                return NotFound();
            }

            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
            if (anuncio.VendedorId != vendedorId)
            {
                return Forbid();
            }

            // Apagar imagens marcadas
            if (viewModel.ImagensARemover != null && viewModel.ImagensARemover.Any())
            {
                foreach (var imagemId in viewModel.ImagensARemover)
                {
                    var imagem = anuncio.ImagemAnuncios.FirstOrDefault(i => i.ImagemId == imagemId);
                    if (imagem != null)
                    {
                        string oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath, imagem.ImagemUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                        _context.ImagemAnuncios.Remove(imagem);
                    }
                }
            }

            // Processar imagens usando método helper unificado
            await ProcessarImagensAsync(anuncio.AnuncioId, viewModel.NovasImagens);

            var marcaNome = await _context.Marcas.Where(m => m.MarcaId == viewModel.MarcaId).Select(m => m.Nome).FirstOrDefaultAsync();
            var modeloNome = await _context.Modelos.Where(m => m.ModeloId == viewModel.ModeloId).Select(m => m.Nome).FirstOrDefaultAsync();
            string tituloGerado = $"{marcaNome} {modeloNome} {viewModel.Ano}";

            // Atualizar propriedades
            anuncio.Titulo = tituloGerado;
            anuncio.Descricao = viewModel.Descricao;
            anuncio.Preco = viewModel.Preco;
            anuncio.ModeloId = viewModel.ModeloId;
            anuncio.Ano = viewModel.Ano;
            anuncio.Quilometragem = viewModel.Quilometragem;
            anuncio.TipoCombustivelId = viewModel.TipoCombustivelId;
            anuncio.TipoCaixaId = viewModel.TipoCaixaId;
            anuncio.Potencia = viewModel.Potencia;
            anuncio.Cilindrada = viewModel.Cilindrada;
            anuncio.Cor = viewModel.Cor;
            anuncio.NumeroPortas = viewModel.NumeroPortas;
            anuncio.EstadoVeiculo = viewModel.EstadoVeiculo;
            anuncio.GarantiaMeses = viewModel.GarantiaMeses;
            anuncio.AceitaRetoma = viewModel.AceitaRetoma;
            anuncio.Versao = viewModel.Versao;
            anuncio.Localizacao = viewModel.Localizacao;

            await _context.SaveChangesAsync();

            // Registrar ação no log
            await _loggingService.LogActionAsync(vendedorId, "Editar Anúncio", $"Anúncio editado: {anuncio.Titulo} (ID: {anuncio.AnuncioId})");

            TempData["SuccessMessage"] = "Anúncio atualizado com sucesso!";
            return RedirectToAction("Index", "Perfil"); // Redireciona para o Perfil
        }

        // --- 5. PÁGINA DE DETALHES [GET] ---
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            if (id == 0)
            {
                return NotFound();
            }

            var anuncio = await _context.Anuncios
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .Include(a => a.Vendedor)
                .Include(a => a.TipoCombustivel)
                .Include(a => a.TipoCaixa)
                .Include(a => a.ImagemAnuncios)
                .Include(a => a.Favoritos)
                    .ThenInclude(f => f.Comprador)
                .Include(a => a.Proposta)
                    .ThenInclude(p => p.Comprador)
                //.Include(a => a.AnuncioExtras) // <-- Removido temporariamente
                //    .ThenInclude(ae => ae.Extra) 
                .FirstOrDefaultAsync(a => a.AnuncioId == id);

            if (anuncio == null)
            {
                return NotFound();
            }

            // Se for o vendedor dono do anúncio, passar estatísticas
            if (User.Identity?.IsAuthenticated == true && (User.IsInRole("Vendedor") || User.HasClaim("TipoUtilizador", "Vendedor")))
            {
                var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
                ViewBag.VendedorId = vendedorId; // Passar vendedorId para a view
                if (vendedorId > 0)
                {
                    if (anuncio.VendedorId == vendedorId)
                    {
                        ViewBag.TotalFavoritos = anuncio.Favoritos?.Count ?? 0;
                        ViewBag.TotalPropostas = anuncio.Proposta?.Count ?? 0;
                        ViewBag.PropostasPendentes = anuncio.Proposta?.Count(p => p.EstadoProposta == "Pendente") ?? 0;
                        ViewBag.Propostas = anuncio.Proposta?.OrderByDescending(p => p.DataProposta).ToList();
                        ViewBag.IsDono = true;
                    }
                }
            }
            else
            {
                ViewBag.VendedorId = 0; // Garantir que está definido mesmo quando não é vendedor
            }

            // Verificar se o comprador logado já tem proposta pendente para este anúncio
            if (User.Identity?.IsAuthenticated == true && (User.IsInRole("Comprador") || User.HasClaim("TipoUtilizador", "Comprador")))
            {
                var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
                if (compradorId > 0)
                {
                    var propostaPendente = await _context.Proposta
                        .FirstOrDefaultAsync(p => p.CompradorId == compradorId && 
                                                 p.AnuncioId == id && 
                                                 p.EstadoProposta == "Pendente");
                    ViewBag.TemPropostaPendente = propostaPendente != null;
                }
            }
            else
            {
                ViewBag.TemPropostaPendente = false;
            }

            return View(anuncio);
        }

        // --- 6. MOSTRAR PÁGINA DE APAGAR [GET] ---
        [HttpGet]
        [Authorize(Policy = "ApenasVendedores")]
        public async Task<IActionResult> Delete(int id)
        {
            if (id == 0) return NotFound();

            var anuncio = await _context.Anuncios
                .Include(a => a.Modelo).ThenInclude(m => m.Marca)
                .FirstOrDefaultAsync(m => m.AnuncioId == id);

            if (anuncio == null) return NotFound();

            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
            if (anuncio.VendedorId != vendedorId) return Forbid();

            return View(anuncio);
        }

        // --- 7. CONFIRMAR APAGAR [POST] ---
        [HttpPost, ActionName("Delete")]
        [Authorize(Policy = "ApenasVendedores")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var anuncio = await _context.Anuncios
                .Include(a => a.ImagemAnuncios)
                .FirstOrDefaultAsync(a => a.AnuncioId == id);

            if (anuncio == null) return NotFound();

            var vendedorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);
            if (anuncio.VendedorId != vendedorId) return Forbid();

            // 1. Apagar mensagens relacionadas às conversas deste anúncio
            var conversas = await _context.Conversas
                .Where(c => c.AnuncioId == id)
                .Include(c => c.Mensagems)
                .ToListAsync();

            foreach (var conversa in conversas)
            {
                _context.Mensagems.RemoveRange(conversa.Mensagems);
            }

            // 2. Apagar conversas relacionadas ao anúncio
            _context.Conversas.RemoveRange(conversas);

            // 3. Apagar propostas relacionadas ao anúncio
            var propostas = await _context.Proposta
                .Where(p => p.AnuncioId == id)
                .ToListAsync();
            _context.Proposta.RemoveRange(propostas);

            // 4. Apagar favoritos relacionados ao anúncio
            var favoritos = await _context.Favoritos
                .Where(f => f.AnuncioId == id)
                .ToListAsync();
            _context.Favoritos.RemoveRange(favoritos);

            // 5. Apagar avaliações relacionadas ao anúncio
            var avaliacoes = await _context.AvaliacaoVendedors
                .Where(a => a.AnuncioId == id)
                .ToListAsync();
            _context.AvaliacaoVendedors.RemoveRange(avaliacoes);

            // 6. Apagar relações AnuncioExtra (tabela de junção) usando SQL direto
            await _context.Database.ExecuteSqlRawAsync(
                "DELETE FROM Anuncio_Extra WHERE AnuncioID = {0}", id);

            // 7. Apagar imagens físicas e registos
            foreach (var imagem in anuncio.ImagemAnuncios)
            {
                string filePath = Path.Combine(_webHostEnvironment.WebRootPath, imagem.ImagemUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }
            _context.ImagemAnuncios.RemoveRange(anuncio.ImagemAnuncios);

            // 8. Por fim, apagar o anúncio
            var tituloAnuncio = anuncio.Titulo; // Guardar antes de apagar
            _context.Anuncios.Remove(anuncio);
            await _context.SaveChangesAsync();

            // Registrar ação no log
            await _loggingService.LogActionAsync(vendedorId, "Apagar Anúncio", $"Anúncio apagado: {tituloAnuncio} (ID: {id})");

            TempData["SuccessMessage"] = "Anúncio apagado com sucesso!";
            return RedirectToAction("Index", "Perfil");
        }


        // --- 8. FUNÇÃO HELPER (AJAX) ---
        [HttpGet]
        public async Task<IActionResult> GetModelosPorMarca(int marcaId)
        {
            var modelos = await _context.Modelos
                                  .Where(m => m.MarcaId == marcaId)
                                  .OrderBy(m => m.Nome)
                                  .Select(m => new { m.ModeloId, m.Nome })
                                  .ToListAsync();

            return Json(modelos);
        }

        // --- 9. FUNÇÃO HELPER (RE-POPULAR DROPDOWNS) ---
        private async Task PopularDropdownsVM(AnuncioCreateViewModel viewModel)
        {
            viewModel.Marcas = new SelectList(await _context.Marcas.OrderBy(m => m.Nome).ToListAsync(), "MarcaId", "Nome", viewModel.MarcaId);
            viewModel.Modelos = new SelectList(await _context.Modelos.Where(m => m.MarcaId == viewModel.MarcaId).ToListAsync(), "ModeloId", "Nome", viewModel.ModeloId);
            viewModel.TiposCombustivel = new SelectList(await _context.TipoCombustivels.ToListAsync(), "TipoCombustivelId", "Nome", viewModel.TipoCombustivelId);
            viewModel.TiposCaixa = new SelectList(await _context.TipoCaixas.ToListAsync(), "TipoCaixaId", "Nome", viewModel.TipoCaixaId);
        }

        // --- 10. MÉTODO HELPER UNIFICADO PARA PROCESSAR IMAGENS ---
        private async Task ProcessarImagensAsync(int anuncioId, IFormFile[]? imagens)
        {
            if (imagens == null || imagens.Length == 0)
                return;

            string uploadsDir = Path.Combine(_webHostEnvironment.WebRootPath, "uploads/anuncios");
            Directory.CreateDirectory(uploadsDir);

            // Obter ordem inicial
            var imagensExistentes = await _context.ImagemAnuncios
                .Where(i => i.AnuncioId == anuncioId)
                .ToListAsync();
            int ordemInicial = imagensExistentes.Any() ? imagensExistentes.Max(i => i.Ordem ?? 0) : 0;
            int ordem = ordemInicial + 1;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            bool imagensAdicionadas = false;

            foreach (var imagemFile in imagens)
            {
                // Validar ficheiro
                if (imagemFile == null || imagemFile.Length == 0)
                    continue;

                // Validar extensão
                var fileExtension = Path.GetExtension(imagemFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension))
                    continue;

                try
                {
                    // Gerar nome único
                    string uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
                    string filePath = Path.Combine(uploadsDir, uniqueFileName);

                    // Guardar ficheiro
                    using (var fs = new FileStream(filePath, FileMode.Create))
                    {
                        await imagemFile.CopyToAsync(fs);
                    }

                    // Adicionar à base de dados
                    var imagemBD = new ImagemAnuncio
                    {
                        AnuncioId = anuncioId,
                        ImagemUrl = "/uploads/anuncios/" + uniqueFileName,
                        Ordem = ordem
                    };
                    _context.ImagemAnuncios.Add(imagemBD);
                    ordem++;
                    imagensAdicionadas = true;
                }
                catch
                {
                    // Continuar mesmo se uma imagem falhar
                    continue;
                }
            }

            // Guardar apenas se houver imagens adicionadas
            if (imagensAdicionadas)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}