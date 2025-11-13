using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models
{
    [Table("Anuncio")]
    public partial class Anuncio
    {
        [Key]
        [Column("AnuncioID")]
        public int AnuncioId { get; set; }

        [Column("VendedorID")]
        public int VendedorId { get; set; }

        [StringLength(200)]
        [Unicode(false)]
        public string Titulo { get; set; } = null!;

        [Column(TypeName = "text")]
        public string? Descricao { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Preco { get; set; }

        [Column(TypeName = "datetime2")]
        public DateTime? DataPublicacao { get; set; }

        [StringLength(30)]
        [Unicode(false)]
        public string EstadoAnuncio { get; set; } = null!;

        public bool? Visibilidade { get; set; }

        public int? ContadorVisitas { get; set; }

        [Column("ModeloID")]
        public int ModeloId { get; set; }

        [Column("TipoCombustivelID")]
        public int TipoCombustivelId { get; set; }

        [Column("TipoCaixaID")]
        public int? TipoCaixaId { get; set; }

        public int Ano { get; set; }

        public int? Mes { get; set; }

        public int Quilometragem { get; set; }

        public int? Potencia { get; set; }

        public int? Cilindrada { get; set; }

        [StringLength(50)]
        [Unicode(false)]
        public string? Cor { get; set; }

        public int? NumeroPortas { get; set; }

        [StringLength(30)]
        [Unicode(false)]
        public string? EstadoVeiculo { get; set; }

        // --- PROPRIEDADES QUE FALTAVAM ---
        public int? GarantiaMeses { get; set; }
        public bool? AceitaRetoma { get; set; }
        [StringLength(100)]
        [Unicode(false)]
        public string? Versao { get; set; }
        [StringLength(100)]
        [Unicode(false)]
        public string? Localizacao { get; set; }

        // --- RELAÇÕES (Navigation Properties) ---
        [ForeignKey("ModeloId")]
        public virtual Modelo Modelo { get; set; } = null!;

        [ForeignKey("TipoCaixaId")]
        public virtual TipoCaixa? TipoCaixa { get; set; }

        [ForeignKey("TipoCombustivelId")]
        public virtual TipoCombustivel TipoCombustivel { get; set; } = null!;

        [ForeignKey("VendedorId")]
        public virtual Vendedor Vendedor { get; set; } = null!;

        // --- COLEÇÕES (Navigation Properties) ---
        [InverseProperty("Anuncio")]
        public virtual ICollection<ImagemAnuncio> ImagemAnuncios { get; set; } = new List<ImagemAnuncio>();

        [InverseProperty("Anuncio")]
        public virtual ICollection<AvaliacaoVendedor> AvaliacaoVendedors { get; set; } = new List<AvaliacaoVendedor>();

        [InverseProperty("Anuncio")]
        public virtual ICollection<Conversa> Conversas { get; set; } = new List<Conversa>();

        [InverseProperty("Anuncio")]
        public virtual ICollection<Favorito> Favoritos { get; set; } = new List<Favorito>();

        [InverseProperty("Anuncio")]
        public virtual ICollection<Propostum> Proposta { get; set; } = new List<Propostum>();

        [InverseProperty("Anuncio")]
        public virtual ICollection<AnuncioExtra> AnuncioExtras { get; set; } = new List<AnuncioExtra>();
    }
}