using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    /// <summary>
    /// Tabela de mapeamento entre Identity User (string ID) e IDs antigos (int)
    /// Permite compatibilidade entre os dois sistemas
    /// </summary>
    [Table("UserMapping")]
    public class UserMapping
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string IdentityUserId { get; set; } = string.Empty; // ID do Identity (string)

        public int? OldAuthId { get; set; } // ID antigo da tabela Autenticado (int) - nullable para novos utilizadores

        [Required]
        [StringLength(20)]
        public string TipoUtilizador { get; set; } = string.Empty;
    }
}

