using WebApplication1.Models;
using WebApplication1.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using BCrypt.Net;
using System;
using System.Threading.Tasks;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- PÁGINA DE ESCOLHA DE REGISTO ---
        [HttpGet]
        public IActionResult Register()
        {
            return View();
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

            // O Login continua a ser feito pelo Email
            var user = await _context.Autenticados.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "Email ou password inválidos.");
                return View(model);
            }

            // Verificar se o utilizador foi migrado para Identity
            if (user.PasswordHash == "MIGRATED_TO_IDENTITY")
            {
                // Utilizador migrado para Identity - redirecionar para login do Identity
                // Verificar se existe uma conta Identity correspondente
                TempData["InfoMessage"] = $"A conta com o email '{model.Email}' foi criada no novo sistema de autenticação. Por favor, use o formulário de login abaixo.";
                // Redirecionar para a página de login do Identity
                return Redirect("/Identity/Account/Login?email=" + Uri.EscapeDataString(model.Email));
            }

            // Verificar password apenas se não foi migrado
            try
            {
                if (!BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                {
                    ModelState.AddModelError("", "Email ou password inválidos.");
                    return View(model);
                }
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Hash inválido - pode ser que o utilizador foi migrado mas não marcado corretamente
                ModelState.AddModelError("", "Erro ao verificar password. Por favor, contacte o suporte ou use o login do Identity.");
                return View(model);
            }

            if (user.EstadoConta != "Ativo")
            {
                ModelState.AddModelError("", "Esta conta está " + user.EstadoConta);
                return View(model);
            }

            var claims = new List<Claim>
            {
                // --- AQUI ESTÁ A CORREÇÃO (Tratamento de Nulo) ---
                // Se o Username for nulo (contas antigas), usa o Email como fallback.
                new Claim(ClaimTypes.Name, user.Username ?? user.Email!),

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
            // Fazer logout do esquema antigo (Cookies) se existir
            // Verificar se o utilizador está autenticado com o sistema antigo (tem claim TipoUtilizador mas não tem roles do Identity)
            if (User.Identity?.IsAuthenticated == true)
            {
                var isOldSystem = (User.HasClaim("TipoUtilizador", "Vendedor") || 
                                  User.HasClaim("TipoUtilizador", "Comprador") || 
                                  User.HasClaim("TipoUtilizador", "Admin")) &&
                                 !User.IsInRole("Vendedor") && 
                                 !User.IsInRole("Comprador") && 
                                 !User.IsInRole("Admin");
                
                if (isOldSystem)
                {
                    // Utilizador do sistema antigo - fazer logout do esquema Cookies
                    try
                    {
                        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    }
                    catch (InvalidOperationException)
                    {
                        // Esquema não registrado - ignorar (pode acontecer se já estiver usando Identity)
                    }
                }
            }
            
            return RedirectToAction("Index", "Home");
        }

        // --- REGISTO VENDEDOR (Atualizado) ---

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

            if (await _context.Autenticados.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Este nome de utilizador já está a ser utilizado.");
                return View(model);
            }

            var autenticado = new Autenticado
            {
                Email = model.Email,
                Username = model.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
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
                Nif = model.NIF,
                Morada = model.Morada,
                Localidade = model.Localidade,
                CodigoPostal = model.CodigoPostal
            };
            _context.Vendedors.Add(vendedor);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registo efetuado com sucesso! Pode fazer login.";
            return RedirectToAction("Login");
        }

        // --- REGISTO COMPRADOR (Atualizado) ---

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

            if (await _context.Autenticados.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Este nome de utilizador já está a ser utilizado.");
                return View(model);
            }

            var autenticado = new Autenticado
            {
                Email = model.Email,
                Username = model.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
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
                Telefone = model.Telefone,
                Nif = model.NIF,
                Morada = model.Morada,
                Localidade = model.Localidade,
                CodigoPostal = model.CodigoPostal
            };
            _context.Compradors.Add(comprador);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registo efetuado com sucesso! Pode fazer login.";
            return RedirectToAction("Login");
        }
    }
}