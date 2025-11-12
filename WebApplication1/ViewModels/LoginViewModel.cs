using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [Required(ErrorMessage = "A password é obrigatória")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty; // <-- CORRIGE O AVISO

        [Display(Name = "Lembrar-me")]
        public bool RememberMe { get; set; }
    }
}