using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

namespace Teklif_Sepeti.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly SmtpSettings _smtpSettings;
        private readonly ILogger<EmailSender> _logger;
        private readonly IHostEnvironment _environment;

        public EmailSender(IOptions<SmtpSettings> smtpSettings, ILogger<EmailSender> logger, IHostEnvironment environment)
        {
            _smtpSettings = smtpSettings.Value;
            _logger = logger;
            _environment = environment;
        }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
            => SendEmailAsync(email, subject, htmlMessage, attachment: null);

        public virtual async Task SendEmailAsync(string email, string subject, string htmlMessage, EmailAttachment? attachment)
        {
            if (!_smtpSettings.IsConfigured)
            {
                if (_environment.IsDevelopment())
                {
                    // Geliştirme ortamında SMTP yoksa e-postayı loga yaz ki onay linkine tıklanabilsin.
                    _logger.LogWarning(
                        "SMTP yapılandırılmamış, e-posta gönderilmedi. Alıcı: {Email}, Konu: {Subject}\n{Body}",
                        email, subject, htmlMessage);
                    return;
                }

                throw new InvalidOperationException(
                    "SMTP ayarları eksik. 'SmtpSettings:Password' değerini User Secrets veya ortam değişkeni olarak tanımlayın.");
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_smtpSettings.SenderEmail, _smtpSettings.SenderName),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            message.To.Add(email);

            if (attachment != null)
            {
                message.Attachments.Add(new Attachment(new MemoryStream(attachment.Content), attachment.FileName, attachment.ContentType));
            }

            using var client = new SmtpClient(_smtpSettings.Host, _smtpSettings.Port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(
                    string.IsNullOrWhiteSpace(_smtpSettings.Username) ? _smtpSettings.SenderEmail : _smtpSettings.Username,
                    _smtpSettings.Password)
            };

            try
            {
                await client.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "E-posta gönderilemedi. Alıcı: {Email}, Konu: {Subject}", email, subject);
                throw;
            }
        }
    }

    public record EmailAttachment(byte[] Content, string FileName, string ContentType);
}
