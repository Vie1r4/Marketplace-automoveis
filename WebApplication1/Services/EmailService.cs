using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Hosting;

namespace WebApplication1.Services
{
    /// <summary>
    /// Serviço de envio de emails usando SMTP
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        /// <summary>
        /// Envia um email genérico
        /// </summary>
        public async Task<bool> EnviarEmailAsync(string para, string assunto, string corpo, bool ehHtml = true)
        {
            try
            {
                // Se não estiver configurado, não enviar (modo desenvolvimento)
                if (string.IsNullOrEmpty(_emailSettings.SmtpServer) || string.IsNullOrEmpty(_emailSettings.FromEmail))
                {
                    _logger.LogWarning("Email não configurado. Email não enviado para: {Para}, Assunto: {Assunto}", para, assunto);
                    return false;
                }

                // Remover espaços da senha (senha de app pode ter espaços)
                var senhaLimpa = _emailSettings.SmtpPassword?.Replace(" ", "") ?? string.Empty;

                _logger.LogInformation("Tentando enviar email para: {Para}, Assunto: {Assunto}", para, assunto);
                _logger.LogInformation("SMTP Server: {Server}, Port: {Port}, Username: {Username}", 
                    _emailSettings.SmtpServer, _emailSettings.SmtpPort, _emailSettings.SmtpUsername);

                using (var client = new SmtpClient(_emailSettings.SmtpServer, _emailSettings.SmtpPort))
                {
                    client.EnableSsl = _emailSettings.EnableSsl;
                    client.Credentials = new NetworkCredential(_emailSettings.SmtpUsername, senhaLimpa);

                    using (var mensagem = new MailMessage())
                    {
                        mensagem.From = new MailAddress(_emailSettings.FromEmail, _emailSettings.FromName);
                        mensagem.To.Add(new MailAddress(para));
                        mensagem.Subject = assunto;
                        mensagem.Body = corpo;
                        mensagem.IsBodyHtml = ehHtml;

                        await client.SendMailAsync(mensagem);
                        _logger.LogInformation("Email enviado com sucesso para: {Para}, Assunto: {Assunto}", para, assunto);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao enviar email para: {Para}, Assunto: {Assunto}", para, assunto);
                return false;
            }
        }

        /// <summary>
        /// Envia notificação de nova proposta recebida
        /// </summary>
        public async Task EnviarNotificacaoNovaPropostaAsync(string emailVendedor, string nomeVendedor, string nomeComprador, decimal valorProposta, string tituloAnuncio, int anuncioId)
        {
            var assunto = $"Nova Proposta Recebida - {tituloAnuncio}";
            var corpo = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f5f5f5;'>
                        <div style='background-color: #D97706; color: white; padding: 20px; border-radius: 5px 5px 0 0;'>
                            <h1 style='margin: 0;'>Nova Proposta Recebida! 🎉</h1>
                        </div>
                        <div style='background-color: white; padding: 30px; border-radius: 0 0 5px 5px;'>
                            <p>Olá <strong>{nomeVendedor}</strong>,</p>
                            <p>Recebeu uma nova proposta para o seu anúncio:</p>
                            <div style='background-color: #f8f9fa; padding: 15px; border-left: 4px solid #D97706; margin: 20px 0;'>
                                <p style='margin: 5px 0;'><strong>Anúncio:</strong> {tituloAnuncio}</p>
                                <p style='margin: 5px 0;'><strong>Comprador:</strong> {nomeComprador}</p>
                                <p style='margin: 5px 0;'><strong>Valor Proposto:</strong> <span style='color: #D97706; font-size: 1.2em; font-weight: bold;'>{valorProposta:C}</span></p>
                            </div>
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='{_emailSettings.BaseUrl}/Anuncio/Details/{anuncioId}' 
                                   style='background-color: #D97706; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block;'>
                                    Ver Proposta
                                </a>
                            </p>
                            <p style='margin-top: 30px; font-size: 0.9em; color: #666;'>
                                Aceda à plataforma para aceitar ou recusar a proposta.
                            </p>
                        </div>
                        <div style='text-align: center; padding: 20px; color: #666; font-size: 0.8em;'>
                            <p>Chassos e Vinho Verde - Marketplace de Veículos</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmailAsync(emailVendedor, assunto, corpo);
        }

        /// <summary>
        /// Envia notificação de proposta aceite
        /// </summary>
        public async Task EnviarNotificacaoPropostaAceiteAsync(string emailComprador, string nomeComprador, string nomeVendedor, decimal valorProposta, string tituloAnuncio, int anuncioId)
        {
            var assunto = $"Proposta Aceite - {tituloAnuncio}";
            var corpo = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f5f5f5;'>
                        <div style='background-color: #28a745; color: white; padding: 20px; border-radius: 5px 5px 0 0;'>
                            <h1 style='margin: 0;'>Proposta Aceite! ✅</h1>
                        </div>
                        <div style='background-color: white; padding: 30px; border-radius: 0 0 5px 5px;'>
                            <p>Olá <strong>{nomeComprador}</strong>,</p>
                            <p>Temos uma ótima notícia! A sua proposta foi <strong style='color: #28a745;'>aceite</strong>!</p>
                            <div style='background-color: #d4edda; padding: 15px; border-left: 4px solid #28a745; margin: 20px 0;'>
                                <p style='margin: 5px 0;'><strong>Anúncio:</strong> {tituloAnuncio}</p>
                                <p style='margin: 5px 0;'><strong>Vendedor:</strong> {nomeVendedor}</p>
                                <p style='margin: 5px 0;'><strong>Valor Aceite:</strong> <span style='color: #28a745; font-size: 1.2em; font-weight: bold;'>{valorProposta:C}</span></p>
                            </div>
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='{_emailSettings.BaseUrl}/Anuncio/Details/{anuncioId}' 
                                   style='background-color: #28a745; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block;'>
                                    Ver Anúncio
                                </a>
                            </p>
                            <p style='margin-top: 30px; font-size: 0.9em; color: #666;'>
                                Entre em contacto com o vendedor para finalizar a compra.
                            </p>
                        </div>
                        <div style='text-align: center; padding: 20px; color: #666; font-size: 0.8em;'>
                            <p>Chassos e Vinho Verde - Marketplace de Veículos</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmailAsync(emailComprador, assunto, corpo);
        }

        /// <summary>
        /// Envia notificação de proposta recusada
        /// </summary>
        public async Task EnviarNotificacaoPropostaRecusadaAsync(string emailComprador, string nomeComprador, string nomeVendedor, decimal valorProposta, string tituloAnuncio, int anuncioId)
        {
            var assunto = $"Proposta Recusada - {tituloAnuncio}";
            var corpo = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f5f5f5;'>
                        <div style='background-color: #dc3545; color: white; padding: 20px; border-radius: 5px 5px 0 0;'>
                            <h1 style='margin: 0;'>Proposta Recusada</h1>
                        </div>
                        <div style='background-color: white; padding: 30px; border-radius: 0 0 5px 5px;'>
                            <p>Olá <strong>{nomeComprador}</strong>,</p>
                            <p>Informamos que a sua proposta para o anúncio <strong>{tituloAnuncio}</strong> foi recusada pelo vendedor.</p>
                            <div style='background-color: #f8d7da; padding: 15px; border-left: 4px solid #dc3545; margin: 20px 0;'>
                                <p style='margin: 5px 0;'><strong>Anúncio:</strong> {tituloAnuncio}</p>
                                <p style='margin: 5px 0;'><strong>Vendedor:</strong> {nomeVendedor}</p>
                                <p style='margin: 5px 0;'><strong>Valor Proposto:</strong> {valorProposta:C}</p>
                            </div>
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='{_emailSettings.BaseUrl}/Home/Index' 
                                   style='background-color: #D97706; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block;'>
                                    Explorar Outros Anúncios
                                </a>
                            </p>
                            <p style='margin-top: 30px; font-size: 0.9em; color: #666;'>
                                Não desista! Continue a explorar os nossos anúncios para encontrar o veículo perfeito.
                            </p>
                        </div>
                        <div style='text-align: center; padding: 20px; color: #666; font-size: 0.8em;'>
                            <p>Chassos e Vinho Verde - Marketplace de Veículos</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmailAsync(emailComprador, assunto, corpo);
        }

        /// <summary>
        /// Envia notificação de nova mensagem
        /// </summary>
        public async Task EnviarNotificacaoNovaMensagemAsync(string emailDestinatario, string nomeDestinatario, string nomeRemetente, string conteudoMensagem, string tituloAnuncio, int conversaId)
        {
            var assunto = $"Nova Mensagem - {tituloAnuncio}";
            var mensagemPreview = conteudoMensagem.Length > 100 ? conteudoMensagem.Substring(0, 100) + "..." : conteudoMensagem;
            
            var corpo = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f5f5f5;'>
                        <div style='background-color: #007bff; color: white; padding: 20px; border-radius: 5px 5px 0 0;'>
                            <h1 style='margin: 0;'>Nova Mensagem 💬</h1>
                        </div>
                        <div style='background-color: white; padding: 30px; border-radius: 0 0 5px 5px;'>
                            <p>Olá <strong>{nomeDestinatario}</strong>,</p>
                            <p>Recebeu uma nova mensagem de <strong>{nomeRemetente}</strong> sobre o anúncio:</p>
                            <div style='background-color: #e7f3ff; padding: 15px; border-left: 4px solid #007bff; margin: 20px 0;'>
                                <p style='margin: 5px 0;'><strong>Anúncio:</strong> {tituloAnuncio}</p>
                                <p style='margin: 5px 0;'><strong>De:</strong> {nomeRemetente}</p>
                                <p style='margin: 15px 0 5px 0;'><strong>Mensagem:</strong></p>
                                <p style='margin: 5px 0; padding: 10px; background-color: white; border-radius: 5px; font-style: italic;'>{mensagemPreview}</p>
                            </div>
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='{_emailSettings.BaseUrl}/Conversa/Iniciar?conversaId={conversaId}' 
                                   style='background-color: #007bff; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block;'>
                                    Responder
                                </a>
                            </p>
                            <p style='margin-top: 30px; font-size: 0.9em; color: #666;'>
                                Aceda à plataforma para ver a mensagem completa e responder.
                            </p>
                        </div>
                        <div style='text-align: center; padding: 20px; color: #666; font-size: 0.8em;'>
                            <p>Chassos e Vinho Verde - Marketplace de Veículos</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmailAsync(emailDestinatario, assunto, corpo);
        }

        /// <summary>
        /// Envia notificação de status do anúncio alterado
        /// </summary>
        public async Task EnviarNotificacaoStatusAnuncioAsync(string emailVendedor, string nomeVendedor, string tituloAnuncio, string novoStatus, int anuncioId)
        {
            var assunto = $"Status do Anúncio Alterado - {tituloAnuncio}";
            var corStatus = novoStatus == "Ativo" ? "#28a745" : novoStatus == "Vendido" ? "#17a2b8" : "#dc3545";
            var iconeStatus = novoStatus == "Ativo" ? "✅" : novoStatus == "Vendido" ? "🎉" : "⚠️";
            
            var corpo = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f5f5f5;'>
                        <div style='background-color: {corStatus}; color: white; padding: 20px; border-radius: 5px 5px 0 0;'>
                            <h1 style='margin: 0;'>Status do Anúncio Alterado {iconeStatus}</h1>
                        </div>
                        <div style='background-color: white; padding: 30px; border-radius: 0 0 5px 5px;'>
                            <p>Olá <strong>{nomeVendedor}</strong>,</p>
                            <p>O status do seu anúncio foi alterado:</p>
                            <div style='background-color: #f8f9fa; padding: 15px; border-left: 4px solid {corStatus}; margin: 20px 0;'>
                                <p style='margin: 5px 0;'><strong>Anúncio:</strong> {tituloAnuncio}</p>
                                <p style='margin: 5px 0;'><strong>Novo Status:</strong> <span style='color: {corStatus}; font-weight: bold; font-size: 1.1em;'>{novoStatus}</span></p>
                            </div>
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='{_emailSettings.BaseUrl}/Anuncio/Details/{anuncioId}' 
                                   style='background-color: {corStatus}; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block;'>
                                    Ver Anúncio
                                </a>
                            </p>
                        </div>
                        <div style='text-align: center; padding: 20px; color: #666; font-size: 0.8em;'>
                            <p>Chassos e Vinho Verde - Marketplace de Veículos</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmailAsync(emailVendedor, assunto, corpo);
        }
    }

    /// <summary>
    /// Configurações de email
    /// </summary>
    public class EmailSettings
    {
        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpUsername { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public bool EnableSsl { get; set; } = true;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = "Chassos e Vinho Verde";
        public string BaseUrl { get; set; } = "https://localhost:7221";
    }
}

