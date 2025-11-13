using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Marca")]
[Index("Nome", Name = "UQ__Marca__7D8FE3B29AC5D32A", IsUnique = true)]
public partial class Marca
{
    [Key]
    [Column("MarcaID")]
    public int MarcaId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string Nome { get; set; } = null!;

    [InverseProperty("Marca")]
    public virtual ICollection<Modelo> Modelos { get; set; } = new List<Modelo>();
}
