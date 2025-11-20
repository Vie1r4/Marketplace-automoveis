using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Data;

namespace WebApplication1.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly MarketplaceVeiculosContext _marketplaceContext;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            RoleManager<IdentityRole> roleManager,
            MarketplaceVeiculosContext marketplaceContext)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _roleManager = roleManager;
            _marketplaceContext = marketplaceContext;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public SelectList Roles { get; set; } = new(new List<IdentityRole>(), "Name", "Name");

        public class InputModel
        {
            [Required(ErrorMessage = "Email é obrigatório")]
            [EmailAddress(ErrorMessage = "Email inválido")]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "UserName é obrigatório")]
            [StringLength(100, ErrorMessage = "O UserName deve ter entre {2} e {1} caracteres.", MinimumLength = 3)]
            [Display(Name = "UserName")]
            public string UserName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password é obrigatória")]
            [StringLength(100, ErrorMessage = "A password deve ter pelo menos {2} caracteres.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirmar Password")]
            [Compare("Password", ErrorMessage = "As passwords não coincidem.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Tipo de utilizador é obrigatório")]
            [Display(Name = "Tipo de Utilizador")]
            public string Role { get; set; } = string.Empty;

            [Required(ErrorMessage = "O nome completo é obrigatório")]
            [Display(Name = "Nome Completo")]
            [StringLength(150, ErrorMessage = "O nome não pode exceder 150 caracteres")]
            public string NomeCompleto { get; set; } = string.Empty;

            [Display(Name = "Telefone")]
            [StringLength(20, ErrorMessage = "O telefone não pode exceder 20 caracteres")]
            [Phone(ErrorMessage = "Formato de telefone inválido")]
            public string? Telefone { get; set; }

            [Display(Name = "NIF")]
            [StringLength(9, MinimumLength = 9, ErrorMessage = "O NIF deve ter 9 dígitos")]
            public string? NIF { get; set; }

            [Display(Name = "Morada")]
            [StringLength(255, ErrorMessage = "A morada não pode exceder 255 caracteres")]
            public string? Morada { get; set; }

            [Display(Name = "Localidade")]
            [StringLength(100, ErrorMessage = "A localidade não pode exceder 100 caracteres")]
            public string? Localidade { get; set; }

            [Display(Name = "Código Postal")]
            [StringLength(10, ErrorMessage = "O código postal não pode exceder 10 caracteres")]
            public string? CodigoPostal { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            
            // Carregar roles para dropdown - APENAS Vendedor e Comprador (Admin não pode ser registado)
            var allRoles = await _roleManager.Roles.ToListAsync();
            var allowedRoles = allRoles.Where(r => r.Name == "Vendedor" || r.Name == "Comprador").ToList();
            Roles = new SelectList(allowedRoles, "Name", "Name");
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            
            // Carregar roles para dropdown (caso haja erro) - APENAS Vendedor e Comprador
            var allRoles = _roleManager.Roles.ToList();
            var allowedRoles = allRoles.Where(r => r.Name == "Vendedor" || r.Name == "Comprador").ToList();
            Roles = new SelectList(allowedRoles, "Name", "Name");

            if (ModelState.IsValid)
            {
                // Validar que o role não é Admin
                if (Input.Role == "Admin")
                {
                    ModelState.AddModelError(string.Empty, "Não é possível registar-se como Administrador.");
                    return Page();
                }

                // Normalizar email para comparação (lowercase e trim)
                var normalizedEmail = Input.Email.ToLowerInvariant().Trim();
                
                // Verificar se o email já existe no Identity (case-insensitive)
                var allIdentityUsers = await _userManager.Users
                    .Where(u => u.Email != null)
                    .ToListAsync();
                var existingIdentityUser = allIdentityUsers
                    .FirstOrDefault(u => u.Email!.ToLowerInvariant().Trim() == normalizedEmail);
                if (existingIdentityUser != null)
                {
                    ModelState.AddModelError(string.Empty, "Este email já está registado.");
                    return Page();
                }

                // Verificar se o email já existe na tabela Autenticado (case-insensitive)
                // Carregar todos e comparar em memória para garantir case-insensitive
                var allAutenticados = await _marketplaceContext.Autenticados
                    .Where(a => a.Email != null)
                    .ToListAsync();
                var existingAutenticado = allAutenticados
                    .FirstOrDefault(a => a.Email!.ToLowerInvariant().Trim() == normalizedEmail);
                if (existingAutenticado != null)
                {
                    ModelState.AddModelError(string.Empty, "Este email já está registado.");
                    return Page();
                }

                // Normalizar username para comparação
                var normalizedUserName = Input.UserName.Trim();
                
                // Verificar se o username já existe no Identity (case-insensitive)
                var existingUserByName = allIdentityUsers
                    .FirstOrDefault(u => u.UserName != null && u.UserName.ToLowerInvariant().Trim() == normalizedUserName.ToLowerInvariant());
                if (existingUserByName != null)
                {
                    ModelState.AddModelError(string.Empty, "Este nome de utilizador já está registado.");
                    return Page();
                }

                // Verificar se o username já existe na tabela Autenticado (case-insensitive)
                var allAutenticadosWithUsername = await _marketplaceContext.Autenticados
                    .Where(a => a.Username != null)
                    .ToListAsync();
                var existingAutenticadoByUsername = allAutenticadosWithUsername
                    .FirstOrDefault(a => a.Username!.ToLowerInvariant().Trim() == normalizedUserName.ToLowerInvariant());
                if (existingAutenticadoByUsername != null)
                {
                    ModelState.AddModelError(string.Empty, "Este nome de utilizador já está registado.");
                    return Page();
                }

                var user = CreateUser();

                await _userStore.SetUserNameAsync(user, normalizedUserName, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, normalizedEmail, CancellationToken.None);
                
                user.NomeCompleto = Input.NomeCompleto;
                user.TipoUtilizador = Input.Role;
                user.EstadoConta = "Ativo";
                user.DataRegisto = DateTime.UtcNow;

                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Novo utilizador criado com password.");

                    // Atribuir role ao utilizador
                    await _userManager.AddToRoleAsync(user, Input.Role);

                    // Criar mapeamento de utilizador
                    var userMapping = new UserMapping
                    {
                        IdentityUserId = user.Id,
                        TipoUtilizador = Input.Role
                    };
                    _marketplaceContext.UserMappings.Add(userMapping);
                    
                    // Criar perfil no marketplace (Vendedor ou Comprador)
                    // Nota: Como Vendedor/Comprador usam int ID e Identity usa string,
                    // vamos criar um ID temporário e mapear depois
                    // Por agora, vamos criar uma entrada na tabela Autenticado também para compatibilidade
                    var autenticado = new Autenticado
                    {
                        Email = user.Email!,
                        Username = user.UserName,
                        PasswordHash = "MIGRATED_TO_IDENTITY", // Marcador
                        TipoUtilizador = Input.Role,
                        EstadoConta = "Ativo",
                        DataRegisto = DateTime.UtcNow
                    };
                    _marketplaceContext.Autenticados.Add(autenticado);
                    await _marketplaceContext.SaveChangesAsync();
                    
                    // Atualizar mapeamento com o ID antigo
                    userMapping.OldAuthId = autenticado.AuthId;
                    
                    // Criar perfil no marketplace
                    if (Input.Role == "Vendedor")
                    {
                        var vendedor = new Vendedor
                        {
                            VendedorId = autenticado.AuthId, // Usar ID da tabela Autenticado
                            NomeCompleto = Input.NomeCompleto,
                            Telefone = Input.Telefone,
                            Nif = Input.NIF,
                            Morada = Input.Morada,
                            Localidade = Input.Localidade,
                            CodigoPostal = Input.CodigoPostal,
                            RatingMedio = 0,
                            TotalAvaliacoes = 0
                        };
                        _marketplaceContext.Vendedors.Add(vendedor);
                    }
                    else if (Input.Role == "Comprador")
                    {
                        var comprador = new Comprador
                        {
                            CompradorId = autenticado.AuthId, // Usar ID da tabela Autenticado
                            NomeCompleto = Input.NomeCompleto,
                            Telefone = Input.Telefone,
                            Nif = Input.NIF,
                            Morada = Input.Morada,
                            Localidade = Input.Localidade,
                            CodigoPostal = Input.CodigoPostal
                        };
                        _marketplaceContext.Compradors.Add(comprador);
                    }
                    
                    await _marketplaceContext.SaveChangesAsync();

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return LocalRedirect(returnUrl);
                }
                
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return Page();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Não foi possível criar uma instância de '{nameof(ApplicationUser)}'.");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("A interface IUserEmailStore requer suporte para email.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}

