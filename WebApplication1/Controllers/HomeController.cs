using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using WebApplication1.Models;
using WebApplication1.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Identity;
using System.Linq;

namespace WebApplication1.Controllers
{
    public class HomeController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public HomeController(
            MarketplaceVeiculosContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // Método Index com filtros e paginação
        public async Task<IActionResult> Index(
            int? marcaId, int? modeloId, int? tipoCombustivelId,
            int? tipoCaixaId, decimal? precoMinimo, decimal? precoMaximo,
            int? anoMinimo, int? anoMaximo, int? quilometragemMaxima,
            bool? aceitaRetoma, string? localizacao, string? ordenarPor,
            int page = 1)
        {
            const int pageSize = 12; // nº de anúncios por página

            var viewModel = new FiltroAnunciosViewModel
            {
                MarcaId = marcaId,
                ModeloId = modeloId,
                TipoCombustivelId = tipoCombustivelId,
                TipoCaixaId = tipoCaixaId,
                PrecoMinimo = precoMinimo,
                PrecoMaximo = precoMaximo,
                AnoMinimo = anoMinimo,
                AnoMaximo = anoMaximo,
                QuilometragemMaxima = quilometragemMaxima,
                AceitaRetoma = aceitaRetoma,
                Localizacao = localizacao,
                OrdenarPor = ordenarPor ?? "DataDesc",
                PaginaAtual = page,
                ResultadosPorPagina = pageSize
            };

            // Popular dropdowns
            viewModel.Marcas = new SelectList(await _context.Marcas.OrderBy(m => m.Nome).ToListAsync(), "MarcaId", "Nome", marcaId);
            viewModel.TiposCombustivel = new SelectList(await _context.TipoCombustivels.ToListAsync(), "TipoCombustivelId", "Nome", tipoCombustivelId);
            viewModel.TiposCaixa = new SelectList(await _context.TipoCaixas.ToListAsync(), "TipoCaixaId", "Nome", tipoCaixaId);

            // Carregar modelos se houver marca selecionada
            if (marcaId.HasValue)
            {
                viewModel.Modelos = new SelectList(
                    await _context.Modelos.Where(m => m.MarcaId == marcaId.Value).OrderBy(m => m.Nome).ToListAsync(),
                    "ModeloId", "Nome", modeloId);
            }
            else
            {
                viewModel.Modelos = new SelectList(new List<Modelo>(), "ModeloId", "Nome");
            }

            // Aplicar filtros
            var query = _context.Anuncios
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .Include(a => a.Vendedor)
                .Include(a => a.ImagemAnuncios)
                .Include(a => a.TipoCombustivel)
                .Where(a => a.EstadoAnuncio == "Ativo")
                .AsQueryable();

            if (marcaId.HasValue)
                query = query.Where(a => a.Modelo.MarcaId == marcaId.Value);

            if (modeloId.HasValue)
                query = query.Where(a => a.ModeloId == modeloId.Value);

            if (tipoCombustivelId.HasValue)
                query = query.Where(a => a.TipoCombustivelId == tipoCombustivelId.Value);

            if (tipoCaixaId.HasValue)
                query = query.Where(a => a.TipoCaixaId == tipoCaixaId.Value);

            if (precoMinimo.HasValue)
                query = query.Where(a => a.Preco >= precoMinimo.Value);

            if (precoMaximo.HasValue)
                query = query.Where(a => a.Preco <= precoMaximo.Value);

            if (anoMinimo.HasValue)
                query = query.Where(a => a.Ano >= anoMinimo.Value);

            if (anoMaximo.HasValue)
                query = query.Where(a => a.Ano <= anoMaximo.Value);

            if (quilometragemMaxima.HasValue)
                query = query.Where(a => a.Quilometragem <= quilometragemMaxima.Value);

            if (aceitaRetoma.HasValue)
                query = query.Where(a => a.AceitaRetoma == aceitaRetoma.Value);

            if (!string.IsNullOrWhiteSpace(localizacao))
                query = query.Where(a => a.Localizacao != null && a.Localizacao.Contains(localizacao));

            // Ordenação
            var ordem = ordenarPor ?? "DataDesc";
            query = ordem switch
            {
                "PrecoAsc" => query.OrderBy(a => a.Preco),
                "PrecoDesc" => query.OrderByDescending(a => a.Preco),
                "AnoDesc" => query.OrderByDescending(a => a.Ano),
                "AnoAsc" => query.OrderBy(a => a.Ano),
                "QuilometragemAsc" => query.OrderBy(a => a.Quilometragem),
                "QuilometragemDesc" => query.OrderByDescending(a => a.Quilometragem),
                "MarcaAsc" => query.OrderBy(a => a.Modelo.Marca.Nome).ThenBy(a => a.Modelo.Nome),
                "MarcaDesc" => query.OrderByDescending(a => a.Modelo.Marca.Nome).ThenBy(a => a.Modelo.Nome),
                "DataAsc" => query.OrderBy(a => a.DataPublicacao),
                _ => query.OrderByDescending(a => a.DataPublicacao) // DataDesc ou padrão
            };

            // Paginação
            var totalResultados = await query.CountAsync();
            var totalPaginas = (int)Math.Ceiling(totalResultados / (double)pageSize);

            var anunciosPaginados = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            viewModel.Anuncios = anunciosPaginados;
            viewModel.TotalResultados = totalResultados;
            viewModel.TotalPaginas = totalPaginas;

            // Verificar se existe algum admin
            var hasAdmin = await _roleManager.RoleExistsAsync("Admin") && 
                          (await _userManager.GetUsersInRoleAsync("Admin")).Any();
            ViewData["HasAdmin"] = hasAdmin;

            return View(viewModel);
        }

        // Método AJAX para carregar modelos por marca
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

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        /// <summary>
        /// Página exibida quando um utilizador tenta aceder a um recurso sem autorização
        /// </summary>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
