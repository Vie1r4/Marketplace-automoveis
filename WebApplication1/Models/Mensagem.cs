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
    public int RemetenteId { get; set; }

    [Column("DestinatarioID")]
    public int DestinatarioId { get; set; }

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
    [InverseProperty("MensagemDestinatarios")]
    public virtual Autenticado Destinatario { get; set; } = null!;

    [ForeignKey("RemetenteId")]
    [InverseProperty("MensagemRemetentes")]
    public virtual Autenticado Remetente { get; set; } = null!;

    [ForeignKey("PropostaId")]
    [InverseProperty("Mensagems")]
    public virtual Propostum? Proposta { get; set; }
}
