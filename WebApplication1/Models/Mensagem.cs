using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("Mensagem")]
public partial class Mensagem
{
    [Key]
    [Column("MensagemID")]
    public int MensagemId { get; set; }

    [Column("ConversaID")]
    public int ConversaId { get; set; }

    [Column("RemetenteID")]
    [StringLength(450)]
    public string RemetenteId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column("DestinatarioID")]
    [StringLength(450)]
    public string DestinatarioId { get; set; } = null!; // Agora usa ApplicationUser.Id (string)

    [Column("PropostaID")]
    public int? PropostaId { get; set; }

    [Column(TypeName = "text")]
    public string Conteudo { get; set; } = null!;

    public DateTime? DataEnvio { get; set; }

    public bool? Lida { get; set; }

    [ForeignKey("ConversaId")]
    [InverseProperty("Mensagems")]
    public virtual Conversa Conversa { get; set; } = null!;

    [ForeignKey("DestinatarioId")]
    public virtual ApplicationUser? Destinatario { get; set; }

    [ForeignKey("RemetenteId")]
    public virtual ApplicationUser? Remetente { get; set; }

    [ForeignKey("PropostaId")]
    [InverseProperty("Mensagems")]
    public virtual Propostum? Proposta { get; set; }
}
