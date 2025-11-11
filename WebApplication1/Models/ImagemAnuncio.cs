using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ImagemAnuncio")]
public partial class ImagemAnuncio
{
    [Key]
    [Column("ImagemID")]
    public int ImagemId { get; set; }

    [Column("AnuncioID")]
    public int AnuncioId { get; set; }

    [Column("ImagemURL")]
    [StringLength(255)]
    [Unicode(false)]
    public string ImagemUrl { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string? DescricaoAlt { get; set; }

    public int? Ordem { get; set; }

    [ForeignKey("AnuncioId")]
    [InverseProperty("ImagemAnuncios")]
    public virtual Anuncio Anuncio { get; set; } = null!;
}
