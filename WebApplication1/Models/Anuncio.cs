using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Anuncio")]
public partial class Anuncio
{
    [Key]
    [Column("AnuncioID")]
    public int AnuncioId { get; set; }

    [Column("VendedorID")]
    [StringLength(450)]
    public string VendedorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [StringLength(200)]
    [Unicode(false)]
    public string Titulo { get; set; } = null!;

    [Column(TypeName = "text")]
    public string? Descricao { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Preco { get; set; }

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

    public int? GarantiaMeses { get; set; }

    public bool? AceitaRetoma { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Versao { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Localizacao { get; set; }

    [InverseProperty("Anuncio")]
    public virtual ICollection<AvaliacaoVendedor> AvaliacaoVendedors { get; set; } = new List<AvaliacaoVendedor>();

    [InverseProperty("Anuncio")]
    public virtual ICollection<Conversa> Conversas { get; set; } = new List<Conversa>();

    [InverseProperty("Anuncio")]
    public virtual ICollection<Favorito> Favoritos { get; set; } = new List<Favorito>();

    [InverseProperty("Anuncio")]
    public virtual ICollection<ImagemAnuncio> ImagemAnuncios { get; set; } = new List<ImagemAnuncio>();

    [ForeignKey("ModeloId")]
    [InverseProperty("Anuncios")]
    public virtual Modelo Modelo { get; set; } = null!;

    [InverseProperty("Anuncio")]
    public virtual ICollection<Propostum> Proposta { get; set; } = new List<Propostum>();

    [ForeignKey("TipoCaixaId")]
    [InverseProperty("Anuncios")]
    public virtual TipoCaixa? TipoCaixa { get; set; }

    [ForeignKey("TipoCombustivelId")]
    [InverseProperty("Anuncios")]
    public virtual TipoCombustivel TipoCombustivel { get; set; } = null!;

    [ForeignKey("VendedorId")]
    [InverseProperty("Anuncios")]
    public virtual Vendedor Vendedor { get; set; } = null!;

    [ForeignKey("AnuncioId")]
    [InverseProperty("Anuncios")]
    public virtual ICollection<Extra> Extras { get; set; } = new List<Extra>();
}
