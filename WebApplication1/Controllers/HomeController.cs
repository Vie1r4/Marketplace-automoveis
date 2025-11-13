using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using WebApplication1.Models; // Importa os teus Modelos
using Microsoft.EntityFrameworkCore; // Importa o Entity Framework

namespace WebApplication1.Controllers
{
    public class HomeController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public HomeController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        // Método Index ATUALIZADO
        public async Task<IActionResult> Index()
        {
            var anuncios = await _context.Anuncios
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .Include(a => a.Vendedor)
                .Include(a => a.ImagemAnuncios)
                .Include(a => a.TipoCombustivel) // <-- Inclui o combustível
                .OrderByDescending(a => a.DataPublicacao)
                .Take(12)
                .ToListAsync();

            return View(anuncios);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            // Isto usa o Models/ErrorViewModel.cs
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}