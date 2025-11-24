using WebApplication1.Models;

namespace WebApplication1.Services
{
    /// <summary>
    /// Interface para o serviço de logging de ações do sistema
    /// </summary>
    public interface ILoggingService
    {
        /// <summary>
        /// Regista uma ação no sistema
        /// </summary>
        /// <param name="authId">ID do utilizador que executou a ação (opcional)</param>
        /// <param name="acao">Descrição da ação (ex: "Criar Anúncio", "Bloquear Utilizador")</param>
        /// <param name="detalhes">Detalhes adicionais sobre a ação</param>
        Task LogActionAsync(string? authId, string acao, string? detalhes = null);
    }
}

