using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Conversa")]
public partial class Conversa
{
    [Key]
    [Column("ConversaID")]
    public int ConversaId { get; set; }

    [Column("AnuncioID")]
    public int AnuncioId { get; set; }

    [Column("CompradorID")]
    public int CompradorId { get; set; }

    [Column("VendedorID")]
    public int VendedorId { get; set; }

    public DateTime? DataInicio { get; set; }

    [ForeignKey("AnuncioId")]
    [InverseProperty("Conversas")]
    public virtual Anuncio Anuncio { get; set; } = null!;

    [ForeignKey("CompradorId")]
    [InverseProperty("Conversas")]
    public virtual Comprador Comprador { get; set; } = null!;

    [InverseProperty("Conversa")]
    public virtual ICollection<Mensagem> Mensagems { get; set; } = new List<Mensagem>();

    [ForeignKey("VendedorId")]
    [InverseProperty("Conversas")]
    public virtual Vendedor Vendedor { get; set; } = null!;
}
