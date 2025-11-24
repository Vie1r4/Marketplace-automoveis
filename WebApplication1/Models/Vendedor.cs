using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Vendedor")]
public partial class Vendedor
{
    [Key]
    [Column("VendedorID")]
    [StringLength(450)]
    public string VendedorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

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

    [Column(TypeName = "decimal(3, 2)")]
    public decimal? RatingMedio { get; set; }

    public int? TotalAvaliacoes { get; set; }

    [InverseProperty("Vendedor")]
    public virtual ICollection<Anuncio> Anuncios { get; set; } = new List<Anuncio>();

    [InverseProperty("Vendedor")]
    public virtual ICollection<AvaliacaoVendedor> AvaliacaoVendedors { get; set; } = new List<AvaliacaoVendedor>();

    [InverseProperty("Vendedor")]
    public virtual ICollection<Conversa> Conversas { get; set; } = new List<Conversa>();

    [ForeignKey("VendedorId")]
    public virtual ApplicationUser? VendedorNavigation { get; set; }
}
