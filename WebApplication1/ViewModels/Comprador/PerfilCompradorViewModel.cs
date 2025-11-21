using WebApplication1.Models;

namespace WebApplication1.ViewModels.Comprador
{
    /// <summary>
    /// ViewModel que agrega todos os dados necessários para a página de perfil do Comprador
    /// </summary>
    public class PerfilCompradorViewModel
    {
        /// <summary>
        /// Formulário para editar os dados do comprador
        /// </summary>
        public EditarPerfilCompradorViewModel FormularioPerfil { get; set; } = new();

        /// <summary>
        /// Lista de favoritos do comprador
        /// </summary>
        public IEnumerable<Favorito> Favoritos { get; set; } = new List<Favorito>();

        /// <summary>
        /// Lista de todas as propostas enviadas pelo comprador (mantida para compatibilidade)
        /// </summary>
        public IEnumerable<Propostum> Propostas { get; set; } = new List<Propostum>();

        /// <summary>
        /// Propostas ativas (normalmente, pendentes)
        /// </summary>
        public IEnumerable<Propostum> PropostasAtivas { get; set; } = new List<Propostum>();

        /// <summary>
        /// Histórico de propostas (já processadas)
        /// </summary>
        public IEnumerable<Propostum> HistoricoPropostas { get; set; } = new List<Propostum>();

        /// <summary>
        /// Contador de favoritos
        /// </summary>
        public int TotalFavoritos => Favoritos?.Count() ?? 0;

        /// <summary>
        /// Contador de propostas pendentes
        /// </summary>
        public int PropostasPendentes => PropostasAtivas?.Count() ?? 0;
    }
}
