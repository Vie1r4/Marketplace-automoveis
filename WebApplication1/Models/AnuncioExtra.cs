using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

// Garante que este namespace é o do teu projeto (ex: WebApplication1.Models)
namespace WebApplication1.Models
{
    // O nome da tabela na BD é "Anuncio_Extra"
    [Table("Anuncio_Extra")]
    // Diz ao EF que esta classe tem uma chave composta (AnuncioId + ExtraId)
    [PrimaryKey("AnuncioId", "ExtraId")]
    public partial class AnuncioExtra
    {
        [Key]
        [Column("AnuncioID")]
        public int AnuncioId { get; set; }

        [Key]
        [Column("ExtraID")]
        public int ExtraId { get; set; }

        // --- Relações ---
        [ForeignKey("AnuncioId")]
        // A linha abaixo diz que a propriedade Anuncio NUNCA será nula.
        public virtual Anuncio Anuncio { get; set; } = null!;

        [ForeignKey("ExtraId")]
        public virtual Extra Extra { get; set; } = null!;
    }
}