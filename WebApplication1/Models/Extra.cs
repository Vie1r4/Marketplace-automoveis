using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models
{
    [Table("Extra")]
    [Index("Nome", Name = "UQ__Extra__737584F6A220D58C", IsUnique = true)]
    public partial class Extra
    {
        [Key]
        [Column("ExtraID")]
        public int ExtraId { get; set; }

        [StringLength(100)]
        [Unicode(false)]
        public string Nome { get; set; } = null!;

        [Column(TypeName = "text")]
        public string? Descricao { get; set; }

        [StringLength(50)]
        [Unicode(false)]
        public string? Categoria { get; set; }

        // --- ESTA É A CORREÇÃO ---
        // Em vez de ligar a 'Anuncio', ligamos à tabela de junção 'AnuncioExtra'.
        // O InverseProperty aponta para a propriedade 'Extra' dentro da classe 'AnuncioExtra'.
        [InverseProperty("Extra")]
        public virtual ICollection<AnuncioExtra> AnuncioExtras { get; set; } = new List<AnuncioExtra>();
    }
}