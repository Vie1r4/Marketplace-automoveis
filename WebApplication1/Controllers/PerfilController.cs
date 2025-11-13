using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using Microsoft.AspNetCore.Authorization; // Para proteger a página
using System.Security.Claims; // Para encontrar o ID do utilizador

namespace WebApplication1.Controllers
{
    [Authorize] // Exige que o utilizador esteja logado para aceder a qualquer parte deste controlador
    public class PerfilController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public PerfilController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        // GET: /Perfil/Index
        public async Task<IActionResult> Index()
        {
            // 1. Descobrir quem é o utilizador logado
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var userIdInt = int.Parse(userId);

            // 2. Ir à BD buscar apenas os anúncios deste utilizador
            var meusAnuncios = await _context.Anuncios
                .Where(a => a.VendedorId == userIdInt) // A CONDIÇÃO MÁGICA
                .Include(a => a.Modelo)
                    .ThenInclude(m => m.Marca)
                .Include(a => a.ImagemAnuncios)
                .OrderByDescending(a => a.DataPublicacao)
                .ToListAsync();

            // 3. Enviar a lista para a View
            return View(meusAnuncios);
        }
    }
}