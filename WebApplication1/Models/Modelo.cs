using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Modelo")]
public partial class Modelo
{
    [Key]
    [Column("ModeloID")]
    public int ModeloId { get; set; }

    [Column("MarcaID")]
    public int MarcaId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string Nome { get; set; } = null!;

    [InverseProperty("Modelo")]
    public virtual ICollection<Anuncio> Anuncios { get; set; } = new List<Anuncio>();

    [ForeignKey("MarcaId")]
    [InverseProperty("Modelos")]
    public virtual Marca Marca { get; set; } = null!;
}
