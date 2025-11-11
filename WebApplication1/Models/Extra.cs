using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Extra")]
[Index("Nome", Name = "UQ__Extra__7D8FE3B23ABC7E4D", IsUnique = true)]
public partial class Extra
{
    [Key]
    [Column("ExtraID")]
    public int ExtraId { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string Nome { get; set; } = null!;

    [Column(TypeName = "text")]
    public string? Descricao { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? Categoria { get; set; }

    [ForeignKey("ExtraId")]
    [InverseProperty("Extras")]
    public virtual ICollection<Anuncio> Anuncios { get; set; } = new List<Anuncio>();
}
