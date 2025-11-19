namespace WebApplication1.Services
{
    /// <summary>
    /// Interface para serviço de envio de emails
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Envia um email
        /// </summary>
        /// <param name="para">Email do destinatário</param>
        /// <param name="assunto">Assunto do email</param>
        /// <param name="corpo">Corpo do email (HTML ou texto)</param>
        /// <param name="ehHtml">Indica se o corpo é HTML</param>
        /// <returns>True se enviado com sucesso</returns>
        Task<bool> EnviarEmailAsync(string para, string assunto, string corpo, bool ehHtml = true);
        
        /// <summary>
        /// Envia notificação de nova proposta recebida
        /// </summary>
        Task EnviarNotificacaoNovaPropostaAsync(string emailVendedor, string nomeVendedor, string nomeComprador, decimal valorProposta, string tituloAnuncio, int anuncioId);
        
        /// <summary>
        /// Envia notificação de proposta aceite
        /// </summary>
        Task EnviarNotificacaoPropostaAceiteAsync(string emailComprador, string nomeComprador, string nomeVendedor, decimal valorProposta, string tituloAnuncio, int anuncioId);
        
        /// <summary>
        /// Envia notificação de proposta recusada
        /// </summary>
        Task EnviarNotificacaoPropostaRecusadaAsync(string emailComprador, string nomeComprador, string nomeVendedor, decimal valorProposta, string tituloAnuncio, int anuncioId);
        
        /// <summary>
        /// Envia notificação de nova mensagem
        /// </summary>
        Task EnviarNotificacaoNovaMensagemAsync(string emailDestinatario, string nomeDestinatario, string nomeRemetente, string conteudoMensagem, string tituloAnuncio, int conversaId);
        
        /// <summary>
        /// Envia notificação de status do anúncio alterado
        /// </summary>
        Task EnviarNotificacaoStatusAnuncioAsync(string emailVendedor, string nomeVendedor, string tituloAnuncio, string novoStatus, int anuncioId);
    }
}

