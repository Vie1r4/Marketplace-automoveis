using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication1.Models;
using System.Collections.Generic;

namespace WebApplication1.ViewModels
{
    public class FiltroAnunciosViewModel
    {
        // Filtros
        public int? MarcaId { get; set; }
        public int? ModeloId { get; set; }
        public int? TipoCombustivelId { get; set; }
        public int? TipoCaixaId { get; set; }
        public decimal? PrecoMinimo { get; set; }
        public decimal? PrecoMaximo { get; set; }
        public int? AnoMinimo { get; set; }
        public int? AnoMaximo { get; set; }
        public int? QuilometragemMaxima { get; set; }
        public bool? AceitaRetoma { get; set; }
        public string? Localizacao { get; set; }

        // Ordenação
        public string? OrdenarPor { get; set; }

        // Dropdowns
        public SelectList? Marcas { get; set; }
        public SelectList? Modelos { get; set; }
        public SelectList? TiposCombustivel { get; set; }
        public SelectList? TiposCaixa { get; set; }

        // Resultados
        public IEnumerable<Anuncio> Anuncios { get; set; } = new List<Anuncio>();
        public int TotalResultados { get; set; }

        // Paginação
        public int PaginaAtual { get; set; } = 1;
        public int TotalPaginas { get; set; } = 1;
        public int ResultadosPorPagina { get; set; } = 12;
    }
}

