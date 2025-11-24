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
    [StringLength(450)]
    public string AdminId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [StringLength(150)]
    [Unicode(false)]
    public string NomeCompleto { get; set; } = null!;

    public int? NivelAcesso { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? Telefone { get; set; }

    [ForeignKey("AdminId")]
    public virtual ApplicationUser? AdminNavigation { get; set; }
}
