using WebApplication1.Models;
using WebApplication1.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using BCrypt.Net; // <-- 1. ESTA LINHA CORRIGE OS ERROS CS0234
using System;
using System.Threading.Tasks;

namespace WebApplication1.Controllers
{
    public class AccountController : Controller
    {
        private readonly MarketplaceVeiculosContext _context;

        public AccountController(MarketplaceVeiculosContext context)
        {
            _context = context;
        }

        // --- LOGIN ---

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Autenticados.FirstOrDefaultAsync(u => u.Email == model.Email);

            // Linha 46
            if (user == null || !BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError("", "Email ou password inválidos.");
                return View(model);
            }

            if (user.EstadoConta != "Ativo")
            {
                ModelState.AddModelError("", "Esta conta está " + user.EstadoConta);
                return View(model);
            }

            var claims = new List<Claim>
            {
                // Linha 52 (Corrigido o aviso CS8602)
                new Claim(ClaimTypes.Name, user.Email!),
                new Claim(ClaimTypes.NameIdentifier, user.AuthId.ToString()),
                new Claim("TipoUtilizador", user.TipoUtilizador!)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            user.UltimoLogin = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // --- LOGOUT ---

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // --- REGISTO VENDEDOR ---

        [HttpGet]
        public IActionResult RegisterSeller()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RegisterSeller(RegisterSellerViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _context.Autenticados.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Este email já está a ser utilizado.");
                return View(model);
            }

            var autenticado = new Autenticado
            {
                Email = model.Email,
                // Linha 125
                PasswordHash = BCrypt.HashPassword(model.Password),
                TipoUtilizador = "Vendedor",
                EstadoConta = "Ativo",
                DataRegisto = DateTime.UtcNow
            };
            _context.Autenticados.Add(autenticado);
            await _context.SaveChangesAsync();

            var vendedor = new Vendedor
            {
                VendedorId = autenticado.AuthId,
                NomeCompleto = model.NomeCompleto,
                Telefone = model.Telefone,
                Nif = model.NIF
            };
            _context.Vendedors.Add(vendedor);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registo efetuado com sucesso! Pode fazer login.";
            return RedirectToAction("Login");
        }

        // --- REGISTO COMPRADOR ---

        [HttpGet]
        public IActionResult RegisterBuyer()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RegisterBuyer(RegisterBuyerViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _context.Autenticados.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Este email já está a ser utilizado.");
                return View(model);
            }

            var autenticado = new Autenticado
            {
                Email = model.Email,
                // Linha 173
                PasswordHash = BCrypt.HashPassword(model.Password),
                TipoUtilizador = "Comprador",
                EstadoConta = "Ativo",
                DataRegisto = DateTime.UtcNow
            };
            _context.Autenticados.Add(autenticado);
            await _context.SaveChangesAsync();

            var comprador = new Comprador
            {
                CompradorId = autenticado.AuthId,
                NomeCompleto = model.NomeCompleto,
                Nif = model.NIF
            };
            _context.Compradors.Add(comprador);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registo efetuado com sucesso! Pode fazer login.";
            return RedirectToAction("Login");
        }
    }
}