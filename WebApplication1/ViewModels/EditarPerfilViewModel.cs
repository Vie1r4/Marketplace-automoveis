using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    /// <summary>
    /// ViewModel para editar o perfil do Vendedor
    /// Campos idênticos ao EditarPerfilCompradorViewModel
    /// </summary>
    public class EditarPerfilViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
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
}