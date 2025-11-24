using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Favorito")]
[Index("CompradorId", "AnuncioId", Name = "UQ__Favorito__347476DE2941FBB2", IsUnique = true)]
public partial class Favorito
{
    [Key]
    [Column("FavoritoID")]
    public int FavoritoId { get; set; }

    [Column("CompradorID")]
    [StringLength(450)]
    public string CompradorId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column("AnuncioID")]
    public int AnuncioId { get; set; }

    public DateTime? DataAdicionado { get; set; }

    [ForeignKey("AnuncioId")]
    [InverseProperty("Favoritos")]
    public virtual Anuncio Anuncio { get; set; } = null!;

    [ForeignKey("CompradorId")]
    [InverseProperty("Favoritos")]
    public virtual Comprador Comprador { get; set; } = null!;
}
