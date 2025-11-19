using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    public class RegisterSellerViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [Display(Name = "Nome Completo")]
        public string NomeCompleto { get; set; } = string.Empty;

        // --- CAMPO ADICIONADO ---
        [Required(ErrorMessage = "O nome de utilizador é obrigatório")]
        [Display(Name = "Username")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "O username deve ter entre 3 e 50 caracteres")]
        [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "Username inválido (só letras, números, _, . e -)")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "O telefone é obrigatório")]
        [Phone]
        public string Telefone { get; set; } = string.Empty;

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

        [Required(ErrorMessage = "A password é obrigatória")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A password deve ter pelo menos 6 caracteres")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar password")]
        [Compare("Password", ErrorMessage = "As passwords não coincidem")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}