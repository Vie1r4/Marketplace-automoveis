using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TipoCaixa")]
[Index("Nome", Name = "UQ__TipoCaix__7D8FE3B239ECA263", IsUnique = true)]
public partial class TipoCaixa
{
    [Key]
    [Column("TipoCaixaID")]
    public int TipoCaixaId { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string Nome { get; set; } = null!;

    [InverseProperty("TipoCaixa")]
    public virtual ICollection<Anuncio> Anuncios { get; set; } = new List<Anuncio>();
}
