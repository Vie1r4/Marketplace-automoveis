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
    }
}