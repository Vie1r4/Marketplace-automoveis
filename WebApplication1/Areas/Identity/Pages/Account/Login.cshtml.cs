using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Models;

namespace WebApplication1.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<ApplicationUser> signInManager, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Email ou UserName é obrigatório")]
            [Display(Name = "Email ou UserName")]
            public string EmailOrUserName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password é obrigatória")]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Lembrar-me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // Limpar o cookie de autenticação externa existente
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                // Tentar login com email ou username
                ApplicationUser? user = null;
                
                // Verificar se é email ou username
                if (Input.EmailOrUserName.Contains("@"))
                {
                    user = await _signInManager.UserManager.FindByEmailAsync(Input.EmailOrUserName);
                }
                else
                {
                    user = await _signInManager.UserManager.FindByNameAsync(Input.EmailOrUserName);
                }

                if (user != null)
                {
                    var result = await _signInManager.PasswordSignInAsync(user.UserName!, Input.Password, Input.RememberMe, lockoutOnFailure: false);
                    
                    if (result.Succeeded)
                    {
                        // Atualizar último login
                        user.UltimoLogin = DateTime.UtcNow;
                        await _signInManager.UserManager.UpdateAsync(user);
                        
                        // Adicionar claims customizados para compatibilidade com sistema antigo
                        var claims = new List<System.Security.Claims.Claim>
                        {
                            new System.Security.Claims.Claim("TipoUtilizador", user.TipoUtilizador ?? ""),
                            new System.Security.Claims.Claim("EstadoConta", user.EstadoConta ?? "Ativo")
                        };
                        
                        await _signInManager.UserManager.AddClaimsAsync(user, claims);
                        
                        // Fazer sign in novamente para incluir os novos claims
                        await _signInManager.SignInAsync(user, Input.RememberMe);
                        
                        _logger.LogInformation("Utilizador autenticado com sucesso.");
                        return LocalRedirect(returnUrl);
                    }
                    
                    if (result.IsLockedOut)
                    {
                        _logger.LogWarning("Conta bloqueada.");
                        return RedirectToPage("./Lockout");
                    }
                }

                ModelState.AddModelError(string.Empty, "Tentativa de login inválida.");
            }

            return Page();
        }
    }
}

