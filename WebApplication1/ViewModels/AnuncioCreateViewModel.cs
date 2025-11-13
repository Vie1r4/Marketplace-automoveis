using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication1.Models; // <-- Importante
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels
{
    public class AnuncioCreateViewModel
    {
        public int AnuncioId { get; set; }

        [Required(ErrorMessage = "A descrição é obrigatória")]
        public string Descricao { get; set; } = string.Empty;

        [Required(ErrorMessage = "O preço é obrigatório")]
        [DataType(DataType.Currency)]
        [Range(1, 10000000, ErrorMessage = "O preço deve ser positivo")]
        public decimal Preco { get; set; }

        [Required(ErrorMessage = "A marca é obrigatória")]
        [Display(Name = "Marca")]
        public int MarcaId { get; set; }

        [Required(ErrorMessage = "O modelo é obrigatório")]
        [Display(Name = "Modelo")]
        public int ModeloId { get; set; }

        [Required(ErrorMessage = "O ano é obrigatório")]
        [Range(1900, 2026, ErrorMessage = "Ano inválido")]
        public int Ano { get; set; }

        [Required(ErrorMessage = "A quilometragem é obrigatória")]
        [Display(Name = "Quilometragem (Km)")]
        [Range(0, 5000000, ErrorMessage = "Quilometragem inválida")]
        public int Quilometragem { get; set; }

        [Required(ErrorMessage = "O tipo de combustível é obrigatório")]
        [Display(Name = "Combustível")]
        public int TipoCombustivelId { get; set; }

        [Display(Name = "Tipo de Caixa")]
        public int? TipoCaixaId { get; set; }

        [Display(Name = "Potência (cv)")]
        public int? Potencia { get; set; }

        [Display(Name = "Cilindrada (cc)")]
        public int? Cilindrada { get; set; }

        [StringLength(50)]
        public string? Cor { get; set; }

        [Display(Name = "Nº de Portas")]
        public int? NumeroPortas { get; set; }

        [StringLength(30)]
        [Display(Name = "Condição")]
        public string? EstadoVeiculo { get; set; }

        [Display(Name = "Garantia (meses)")]
        public int GarantiaMeses { get; set; } = 0;

        [Display(Name = "Aceita Retoma")]
        public bool AceitaRetoma { get; set; } = false;

        [StringLength(100)]
        [Display(Name = "Versão (ex: Pack M, Sport...)")]
        public string? Versao { get; set; }

        [StringLength(100)]
        public string? Localizacao { get; set; }

        // --- AQUI ESTÁ A CORREÇÃO ---
        // A propriedade [Required] foi removida.
        [Display(Name = "Adicionar Novas Imagens")]
        public List<IFormFile> NovasImagens { get; set; } = new List<IFormFile>();

        // --- Lista para MOSTRAR imagens existentes ---
        public List<ImagemAnuncio> ImagensExistentes { get; set; } = new List<ImagemAnuncio>();

        // --- Lista de IDs de imagens A REMOVER ---
        public List<int> ImagensARemover { get; set; } = new List<int>();

        // --- Listas para Dropdowns ---
        public SelectList? Marcas { get; set; }
        public SelectList? Modelos { get; set; }
        public SelectList? TiposCombustivel { get; set; }
        public SelectList? TiposCaixa { get; set; }
    }
}