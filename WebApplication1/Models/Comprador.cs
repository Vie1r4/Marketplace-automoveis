using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Comprador")]
public partial class Comprador
{
    [Key]
    [Column("CompradorID")]
    [StringLength(450)]
    public string CompradorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [StringLength(150)]
    [Unicode(false)]
    public string NomeCompleto { get; set; } = null!;

    [Column("NIF")]
    [StringLength(9)]
    [Unicode(false)]
    public string? Nif { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? Telefone { get; set; }

    [StringLength(255)]
    [Unicode(false)]
    public string? Morada { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Localidade { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? CodigoPostal { get; set; }

    [Column("FotoPerfilURL")]
    [StringLength(255)]
    [Unicode(false)]
    public string? FotoPerfilUrl { get; set; }

    [InverseProperty("Comprador")]
    public virtual ICollection<AvaliacaoVendedor> AvaliacaoVendedors { get; set; } = new List<AvaliacaoVendedor>();

    [ForeignKey("CompradorId")]
    public virtual ApplicationUser? CompradorNavigation { get; set; }

    [InverseProperty("Comprador")]
    public virtual ICollection<Conversa> Conversas { get; set; } = new List<Conversa>();

    [InverseProperty("Comprador")]
    public virtual ICollection<Favorito> Favoritos { get; set; } = new List<Favorito>();

    [InverseProperty("Comprador")]
    public virtual ICollection<Propostum> Proposta { get; set; } = new List<Propostum>();
}
