using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Data;

namespace WebApplication1.Services
{
    /// <summary>
    /// Serviço para registar ações do sistema na tabela LogAcoes
    /// </summary>
    public class LoggingService : ILoggingService
    {
        private readonly ApplicationDbContext _context;

        public LoggingService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Regista uma ação no sistema
        /// </summary>
        public async Task LogActionAsync(string? authId, string acao, string? detalhes = null)
        {
            try
            {
                var log = new LogAco
                {
                    AuthId = authId,
                    Acao = acao,
                    Detalhes = detalhes,
                    Timestamp = DateTime.UtcNow
                };

                _context.LogAcoes.Add(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                // Silenciosamente ignora erros de logging para não interromper o fluxo principal
                // Em produção, poderia ser registado num log de erros
            }
        }
    }
}

