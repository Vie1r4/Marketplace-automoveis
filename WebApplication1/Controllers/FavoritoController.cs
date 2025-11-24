using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.Helpers;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Controller responsável pela gestão de favoritos do comprador
    /// </summary>
    [Authorize(Policy = "ApenasCompradores")]
    public class FavoritoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FavoritoController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Adiciona um anúncio aos favoritos do comprador
        /// </summary>
        /// <param name="anuncioId">ID do anúncio a adicionar</param>
        /// <returns>JSON com resultado da operação</returns>
        [HttpPost]
        public async Task<IActionResult> Adicionar(int anuncioId)
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            // Verificar se o anúncio existe
            var anuncio = await _context.Anuncios.FindAsync(anuncioId);
            if (anuncio == null)
            {
                return Json(new { success = false, message = "Anúncio não encontrado." });
            }

            // Verificar se já está nos favoritos
            var favoritoExistente = await _context.Favoritos
                .FirstOrDefaultAsync(f => f.CompradorId == compradorId && f.AnuncioId == anuncioId);

            if (favoritoExistente != null)
            {
                return Json(new { success = false, message = "Este anúncio já está nos seus favoritos." });
            }

            // Adicionar aos favoritos
            var novoFavorito = new Favorito
            {
                CompradorId = compradorId,
                AnuncioId = anuncioId,
                DataAdicionado = DateTime.UtcNow
            };

            _context.Favoritos.Add(novoFavorito);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Anúncio adicionado aos favoritos!" });
        }

        /// <summary>
        /// Remove um anúncio dos favoritos do comprador
        /// </summary>
        /// <param name="anuncioId">ID do anúncio a remover</param>
        /// <returns>Redireciona ou retorna JSON</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remover(int anuncioId)
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var favorito = await _context.Favoritos
                .FirstOrDefaultAsync(f => f.CompradorId == compradorId && f.AnuncioId == anuncioId);

            if (favorito == null)
            {
                TempData["ErrorMessage"] = "Favorito não encontrado.";
                return RedirectToAction("Index", "Comprador");
            }

            _context.Favoritos.Remove(favorito);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Anúncio removido dos favoritos.";
            
            // Se vier de um request AJAX, retorna JSON
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, message = "Favorito removido com sucesso!" });
            }

            return RedirectToAction("Index", "Comprador");
        }

        /// <summary>
        /// Remove um favorito via GET (para links diretos)
        /// </summary>
        /// <param name="anuncioId">ID do anúncio</param>
        /// <returns>Redireciona para o perfil</returns>
        [HttpGet]
        public async Task<IActionResult> RemoverGet(int anuncioId)
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var favorito = await _context.Favoritos
                .FirstOrDefaultAsync(f => f.CompradorId == compradorId && f.AnuncioId == anuncioId);

            if (favorito != null)
            {
                _context.Favoritos.Remove(favorito);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Anúncio removido dos favoritos.";
            }
            else
            {
                TempData["ErrorMessage"] = "Favorito não encontrado.";
            }

            return RedirectToAction("Index", "Comprador");
        }

        /// <summary>
        /// Verifica se um anúncio está nos favoritos do comprador
        /// </summary>
        /// <param name="anuncioId">ID do anúncio</param>
        /// <returns>JSON com true/false</returns>
        [HttpGet]
        public async Task<IActionResult> Verificar(int anuncioId)
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var existe = await _context.Favoritos
                .AnyAsync(f => f.CompradorId == compradorId && f.AnuncioId == anuncioId);

            return Json(new { isFavorito = existe });
        }

        /// <summary>
        /// Exibe a lista de favoritos do comprador
        /// </summary>
        /// <returns>View com lista de favoritos</returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var compradorId = await UserMappingHelper.GetUserIdForControllersAsync(User, _context);

            var favoritos = await _context.Favoritos
                .Where(f => f.CompradorId == compradorId)
                .Include(f => f.Anuncio)
                    .ThenInclude(a => a.Modelo)
                        .ThenInclude(m => m.Marca)
                .Include(f => f.Anuncio)
                    .ThenInclude(a => a.ImagemAnuncios)
                .Include(f => f.Anuncio)
                    .ThenInclude(a => a.Vendedor)
                .OrderByDescending(f => f.DataAdicionado)
                .ToListAsync();

            return View(favoritos);
        }
    }
}
