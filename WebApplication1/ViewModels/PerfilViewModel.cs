using WebApplication1.Models;
using System.Collections.Generic;

namespace WebApplication1.ViewModels
{
    // Este ViewModel "agrega" tudo o que a página de Perfil precisa
    public class PerfilViewModel
    {
        // Parte 1: O formulário para editar os dados
        // (O erro CS0117 desaparece com esta linha)
        public EditarPerfilViewModel FormularioPerfil { get; set; } = new();

        // Parte 2: A lista de anúncios do vendedor
        // (O erro CS0117 desaparece com esta linha)
        public IEnumerable<Anuncio> MeusAnuncios { get; set; } = new List<Anuncio>();

        // Parte 3: A lista de propostas recebidas pelo vendedor (mantida para compatibilidade)
        public IEnumerable<Propostum> PropostasRecebidas { get; set; } = new List<Propostum>();

        // Parte 4: Propostas ativas (pendentes) - requerem ação
        public IEnumerable<Propostum> PropostasAtivas { get; set; } = new List<Propostum>();

        // Parte 5: Histórico de propostas (aceites/recusadas)
        public IEnumerable<Propostum> HistoricoPropostas { get; set; } = new List<Propostum>();

        // Contador de propostas pendentes
        public int PropostasPendentes => PropostasAtivas?.Count() ?? 0;
    }
}