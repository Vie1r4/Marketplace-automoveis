using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Models
{
    /// <summary>
    /// Classe que estende IdentityUser para adicionar propriedades customizadas
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string? NomeCompleto { get; set; }
        public DateTime? DataRegisto { get; set; }
        public DateTime? UltimoLogin { get; set; }
        public string TipoUtilizador { get; set; } = string.Empty; // Vendedor, Comprador, Admin
        public string EstadoConta { get; set; } = "Ativo";
    }
}

