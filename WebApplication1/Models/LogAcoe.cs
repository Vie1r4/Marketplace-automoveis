using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

// Garante que este namespace é o do teu projeto (ex: WebApplication1.Models)
namespace WebApplication1.Models
{
    // O nome da tabela na BD é "LogAcoes"
    [Table("LogAcoes")]
    public partial class LogAcoe
    {
        [Key]
        [Column("LogID")]
        public int LogId { get; set; }

        [Column("AuthID")]
        public int? AuthId { get; set; }

        [StringLength(255)]
        [Unicode(false)]
        public string Acao { get; set; } = null!;

        [Column(TypeName = "text")]
        public string? Detalhes { get; set; }

        [Column(TypeName = "datetime2")]
        public DateTime? Timestamp { get; set; }

        // --- Relação ---
        [ForeignKey("AuthId")]
        // A linha abaixo diz que o Autenticado PODE ser nulo (ON DELETE SET NULL)
        public virtual Autenticado? Auth { get; set; }
    }
}