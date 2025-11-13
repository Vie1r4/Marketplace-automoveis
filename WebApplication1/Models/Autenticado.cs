using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Autenticado")]
[Index("Username", Name = "UQ_Username", IsUnique = true)]
[Index("Email", Name = "UQ__Autentic__A9D105340AE7D935", IsUnique = true)]
public partial class Autenticado
{
    [Key]
    [Column("AuthID")]
    public int AuthId { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string Email { get; set; } = null!;

    [StringLength(255)]
    [Unicode(false)]
    public string PasswordHash { get; set; } = null!;

    public DateTime? DataRegisto { get; set; }

    public DateTime? UltimoLogin { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string TipoUtilizador { get; set; } = null!;

    [StringLength(20)]
    [Unicode(false)]
    public string EstadoConta { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string? Username { get; set; }

    [InverseProperty("AdminNavigation")]
    public virtual Admin? Admin { get; set; }

    [InverseProperty("CompradorNavigation")]
    public virtual Comprador? Comprador { get; set; }

    [InverseProperty("Auth")]
    public virtual ICollection<LogAco> LogAcos { get; set; } = new List<LogAco>();

    [InverseProperty("Destinatario")]
    public virtual ICollection<Mensagem> MensagemDestinatarios { get; set; } = new List<Mensagem>();

    [InverseProperty("Remetente")]
    public virtual ICollection<Mensagem> MensagemRemetentes { get; set; } = new List<Mensagem>();

    [InverseProperty("VendedorNavigation")]
    public virtual Vendedor? Vendedor { get; set; }
}
