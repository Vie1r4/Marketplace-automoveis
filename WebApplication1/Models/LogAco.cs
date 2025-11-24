using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

public partial class LogAco
{
    [Key]
    [Column("LogID")]
    public int LogId { get; set; }

    [Column("AuthID")]
    [StringLength(450)]
    public string? AuthId { get; set; } // Agora usa ApplicationUser.Id (string)

    [StringLength(255)]
    [Unicode(false)]
    public string Acao { get; set; } = null!;

    [Column(TypeName = "text")]
    public string? Detalhes { get; set; }

    public DateTime? Timestamp { get; set; }

    [ForeignKey("AuthId")]
    public virtual ApplicationUser? Auth { get; set; }
}
