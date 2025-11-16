using WebApplication1.Models;

namespace WebApplication1.ViewModels
{
    /// <summary>
    /// ViewModel para exibir uma conversa com suas mensagens
    /// </summary>
    public class ConversaViewModel
    {
        public Conversa Conversa { get; set; } = null!;
        public List<Mensagem> Mensagens { get; set; } = new();
        public string? NovaMensagem { get; set; }
        public int? PropostaId { get; set; } // ID da proposta relacionada, se existir
    }
}

