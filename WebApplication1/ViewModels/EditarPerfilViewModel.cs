using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    // Este ViewModel representa apenas os campos que o Vendedor pode editar
    public class EditarPerfilViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [Display(Name = "Nome Completo")]
        public string NomeCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "O telefone é obrigatório")]
        [Phone]
        public string Telefone { get; set; } = string.Empty;

        [StringLength(9, MinimumLength = 9, ErrorMessage = "O NIF deve ter 9 dígitos")]
        public string? NIF { get; set; }

        [StringLength(255)]
        public string? Morada { get; set; }

        [StringLength(100)]
        public string? Localidade { get; set; }

        [StringLength(10)]
        [Display(Name = "Código Postal")]
        public string? CodigoPostal { get; set; }
    }
}