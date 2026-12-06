
using Microsoft.Extensions.Options;
using SanCarlitos.Configuration;
using System.Net;
using System.Net.Mail;

namespace SanCarlitos.Services.Correo
{
    public sealed class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task EnviarCorreoAsync(
            string destinatario,
            string asunto,
            string mensajeHtml)
        {
            if (string.IsNullOrWhiteSpace(_settings.SenderEmail) ||
                string.IsNullOrWhiteSpace(_settings.AppPassword))
            {
                throw new InvalidOperationException(
                    "La configuración del correo no está completa.");
            }

            using var mensaje = new MailMessage();

            mensaje.From = new MailAddress(
                _settings.SenderEmail,
                _settings.SenderName);

            mensaje.To.Add(destinatario);
            mensaje.Subject = asunto;
            mensaje.Body = mensajeHtml;
            mensaje.IsBodyHtml = true;

            using var cliente = new SmtpClient(
                _settings.SmtpServer,
                _settings.SmtpPort);

            cliente.EnableSsl = true;
            cliente.UseDefaultCredentials = false;
            cliente.Credentials = new NetworkCredential(
                _settings.SenderEmail,
                _settings.AppPassword);

            await cliente.SendMailAsync(mensaje);
        }
    }
}
