using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("AvaliacaoVendedor")]
public partial class AvaliacaoVendedor
{
    [Key]
    [Column("AvaliacaoID")]
    public int AvaliacaoId { get; set; }

    [Column("VendedorID")]
    [StringLength(450)]
    public string VendedorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column("CompradorID")]
    [StringLength(450)]
    public string CompradorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column("AnuncioID")]
    public int? AnuncioId { get; set; }

    public int Rating { get; set; }

    [Column(TypeName = "text")]
    public string? Comentario { get; set; }

    public DateTime? DataAvaliacao { get; set; }

    [ForeignKey("AnuncioId")]
    [InverseProperty("AvaliacaoVendedors")]
    public virtual Anuncio? Anuncio { get; set; }

    [ForeignKey("CompradorId")]
    [InverseProperty("AvaliacaoVendedors")]
    public virtual Comprador Comprador { get; set; } = null!;

    [ForeignKey("VendedorId")]
    [InverseProperty("AvaliacaoVendedors")]
    public virtual Vendedor Vendedor { get; set; } = null!;
}
