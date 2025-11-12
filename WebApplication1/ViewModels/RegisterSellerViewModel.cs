using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    public class RegisterSellerViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [Display(Name = "Nome Completo")]
        public string NomeCompleto { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [Required(ErrorMessage = "O telefone é obrigatório")]
        [Phone]
        public string Telefone { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [StringLength(9, MinimumLength = 9, ErrorMessage = "O NIF deve ter 9 dígitos")]
        public string? NIF { get; set; } // <-- CORRIGE O AVISO (Torna nulo)

        [Required(ErrorMessage = "A password é obrigatória")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A password deve ter pelo menos 6 caracteres")]
        public string Password { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar password")]
        [Compare("Password", ErrorMessage = "As passwords não coincidem")]
        public string ConfirmPassword { get; set; } = string.Empty; // <-- CORRIGE O AVISO
    }
}