using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace StockIQ.API.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task EnviarAsync(string destino, string asunto, string htmlCuerpo)
        {
            var usuario = _config["Email:Usuario"]!;
            var clave = _config["Email:Clave"]!;

            var mensaje = new MimeMessage();
            mensaje.From.Add(new MailboxAddress("StockIQ", usuario));
            mensaje.To.Add(MailboxAddress.Parse(destino));
            mensaje.Subject = asunto;
            mensaje.Body = new BodyBuilder { HtmlBody = htmlCuerpo }.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(usuario, clave);
            await smtp.SendAsync(mensaje);
            await smtp.DisconnectAsync(true);
        }
    }
}