using _2.BusinessLayer.Interface;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace _2.BusinessLayer.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string displayName, string resetLink)
        {
            var smtp = _configuration.GetSection("SmtpSettings");

            var server = smtp["Server"]!;
            var port = int.Parse(smtp["Port"] ?? "587");
            var senderName = smtp["SenderName"] ?? "Lung XAI";
            var senderEmail = smtp["SenderEmail"]!;
            var username = smtp["Username"]!;
            var password = smtp["Password"]!;
            var enableSsl = bool.Parse(smtp["EnableSsl"] ?? "true");

            var safeName = WebUtility.HtmlEncode(displayName);
            var safeLink = WebUtility.HtmlEncode(resetLink);

            var body = $@"
<div style=""font-family:Arial,sans-serif;max-width:560px;margin:auto"">
  <h2>Recuperación de contraseña</h2>
  <p>Hola {safeName},</p>
  <p>Recibimos una solicitud para restablecer tu contraseña. Haz clic en el botón para crear una nueva:</p>
  <p style=""text-align:center;margin:28px 0"">
    <a href=""{safeLink}"" style=""background:#2563eb;color:#fff;padding:12px 24px;border-radius:6px;text-decoration:none"">Restablecer contraseña</a>
  </p>
  <p>Este enlace expira en 30 minutos. Si no solicitaste este cambio, ignora este correo.</p>
  <p style=""color:#666;font-size:12px"">Si el botón no funciona, copia este enlace en tu navegador:<br>{safeLink}</p>
</div>";

            using var message = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = "Recuperación de contraseña - Lung XAI",
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(server, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = enableSsl
            };

            await client.SendMailAsync(message);
        }
    }
}
