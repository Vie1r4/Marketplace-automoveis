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

        // Parte 3: A lista de propostas recebidas pelo vendedor
        public IEnumerable<Propostum> PropostasRecebidas { get; set; } = new List<Propostum>();

        // Contador de propostas pendentes
        public int PropostasPendentes => PropostasRecebidas?.Count(p => p.EstadoProposta == "Pendente") ?? 0;
    }
}