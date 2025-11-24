using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

public partial class Propostum
{
    [Key]
    [Column("PropostaID")]
    public int PropostaId { get; set; }

    [Column("AnuncioID")]
    public int AnuncioId { get; set; }

    [Column("CompradorID")]
    [StringLength(450)]
    public string CompradorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column(TypeName = "decimal(10, 2)")]
    public decimal ValorProposta { get; set; }

    [Column(TypeName = "text")]
    public string? Mensagem { get; set; }

    public DateTime? DataProposta { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string EstadoProposta { get; set; } = null!;

    [ForeignKey("AnuncioId")]
    [InverseProperty("Proposta")]
    public virtual Anuncio Anuncio { get; set; } = null!;

    [ForeignKey("CompradorId")]
    [InverseProperty("Proposta")]
    public virtual Comprador Comprador { get; set; } = null!;

    [InverseProperty("Proposta")]
    public virtual ICollection<Mensagem> Mensagems { get; set; } = new List<Mensagem>();
}
