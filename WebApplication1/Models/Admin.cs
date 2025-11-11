using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Admin")]
public partial class Admin
{
    [Key]
    [Column("AdminID")]
    public int AdminId { get; set; }

    [StringLength(150)]
    [Unicode(false)]
    public string NomeCompleto { get; set; } = null!;

    public int? NivelAcesso { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? Telefone { get; set; }

    [ForeignKey("AdminId")]
    [InverseProperty("Admin")]
    public virtual Autenticado AdminNavigation { get; set; } = null!;
}
