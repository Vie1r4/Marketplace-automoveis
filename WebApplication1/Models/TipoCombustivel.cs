using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TipoCombustivel")]
[Index("Nome", Name = "UQ__TipoComb__7D8FE3B2C8398289", IsUnique = true)]
public partial class TipoCombustivel
{
    [Key]
    [Column("TipoCombustivelID")]
    public int TipoCombustivelId { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string Nome { get; set; } = null!;

    [InverseProperty("TipoCombustivel")]
    public virtual ICollection<Anuncio> Anuncios { get; set; } = new List<Anuncio>();
}
