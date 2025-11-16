using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    /// <summary>
    /// ViewModel para criar uma proposta de compra
    /// </summary>
    public class CriarPropostaViewModel
    {
        [Required]
        public int AnuncioId { get; set; }

        [Display(Name = "Título do Anúncio")]
        public string AnuncioTitulo { get; set; } = string.Empty;

        [Display(Name = "Preço do Anúncio")]
        [DataType(DataType.Currency)]
        public decimal PrecoAnuncio { get; set; }

        [Required(ErrorMessage = "O valor da proposta é obrigatório")]
        [Display(Name = "Valor da Proposta")]
        [DataType(DataType.Currency)]
        [Range(0.01, double.MaxValue, ErrorMessage = "O valor da proposta deve ser superior a 0")]
        public decimal ValorProposta { get; set; }

        [Display(Name = "Mensagem (opcional)")]
        [StringLength(500, ErrorMessage = "A mensagem não pode exceder 500 caracteres")]
        public string? Mensagem { get; set; }
    }
}
