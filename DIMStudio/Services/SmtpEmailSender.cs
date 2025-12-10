using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;

namespace DIMStudio.Services
{
    public class SmtpEmailSender
    {
        private readonly SmtpOptions _options;
        private readonly IWebHostEnvironment _env;

        public SmtpEmailSender(IOptions<SmtpOptions> options, IWebHostEnvironment env)
        {
            _options = options.Value;
            _env = env;
        }

        public async Task SendContactAsync(string nombre, string email, string mensaje)
        {
            var fromAddress = new MailAddress(
                string.IsNullOrWhiteSpace(_options.FromEmail) ? _options.User : _options.FromEmail,
                string.IsNullOrWhiteSpace(_options.FromName) ? "Diego Díaz - Landing" : _options.FromName
            );

            var toAddress = new MailAddress(
                string.IsNullOrWhiteSpace(_options.ToEmail) ? _options.User : _options.ToEmail
            );

            var subject = "Nuevo mensaje desde la landing de Diego Díaz";

            // Encodificamos para evitar problemas de HTML
            var encodedNombre = WebUtility.HtmlEncode(nombre ?? string.Empty);
            var encodedEmail = WebUtility.HtmlEncode(email ?? string.Empty);
            var encodedMensaje = WebUtility.HtmlEncode(mensaje ?? string.Empty)
                                          .Replace("\n", "<br />");

            // HTML del correo (usamos un cid para el logo: cid:logo-ddl)
            var html = @"<!DOCTYPE html>
<html lang=""es"">
<head>
  <meta charset=""utf-8"" />
  <title>Nuevo mensaje de contacto</title>
</head>
<body style=""margin:0;padding:0;background-color:#0f172a;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;"">
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background-color:#0f172a;padding:24px 0;"">
    <tr>
      <td align=""center"">
        <table width=""640"" cellspacing=""0"" cellpadding=""0"" style=""background-color:#020617;border-radius:16px;padding:24px 28px;color:#e5e7eb;border:1px solid #1f2937;"">
          
          <!-- Header con logo -->
          <tr>
            <td style=""padding-bottom:16px;border-bottom:1px solid #1f2937;"">
              <table width=""100%"" cellspacing=""0"" cellpadding=""0"">
                <tr>
                  <td style=""vertical-align:middle;"">
                    <img src=""cid:logo-ddl"" alt=""Diego Díaz"" style=""display:block;height:40px;max-width:160px;border-radius:12px;"" />
                  </td>
                  <td align=""right"" style=""vertical-align:middle;font-size:13px;color:#9ca3af;"">
                    Diego Díaz • Landing<br />
                    <span style=""color:#22c55e;"">Nuevo mensaje de contacto</span>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- Título -->
          <tr>
            <td style=""padding-top:20px;padding-bottom:4px;font-size:18px;font-weight:600;color:#f9fafb;"">
              Nuevo mensaje de contacto
            </td>
          </tr>

          <!-- Intro -->
          <tr>
            <td style=""font-size:14px;color:#e5e7eb;padding-bottom:16px;"">
              Alguien completó el formulario de contacto en tu landing.
            </td>
          </tr>

          <!-- Datos -->
          <tr>
            <td style=""font-size:14px;color:#e5e7eb;padding-bottom:6px;"">
              <strong>Nombre:</strong> " + encodedNombre + @"
            </td>
          </tr>

          <tr>
            <td style=""font-size:14px;color:#e5e7eb;padding-bottom:16px;"">
              <strong>Correo:</strong> <a href=""mailto:" + encodedEmail + @""" style=""color:#38bdf8;text-decoration:none;"">" + encodedEmail + @"</a>
            </td>
          </tr>

          <!-- Mensaje -->
          <tr>
            <td style=""font-size:13px;color:#9ca3af;padding-bottom:6px;"">
              <strong>Mensaje:</strong>
            </td>
          </tr>

          <tr>
            <td style=""background-color:#020617;border-radius:12px;border:1px solid #1f2937;padding:14px 16px;font-size:14px;color:#e5e7eb;"">
              " + encodedMensaje + @"
            </td>
          </tr>

          <!-- Footer pequeño -->
          <tr>
            <td style=""padding-top:20px;font-size:11px;color:#6b7280;"">
              Puedes responder directamente a este correo para continuar la conversación.
            </td>
          </tr>

        </table>
      </td>
    </tr>
  </table>
</body>
</html>";

            var message = new MailMessage(fromAddress, toAddress)
            {
                Subject = subject,
                IsBodyHtml = true
            };

            // Creamos una AlternateView para poder adjuntar el logo como LinkedResource
            var htmlView = AlternateView.CreateAlternateViewFromString(
                html,
                Encoding.UTF8,
                MediaTypeNames.Text.Html
            );

            // Ruta física del logo dentro de wwwroot/img/DDL.png
            var logoPath = Path.Combine(_env.WebRootPath, "img", "DDL.png");

            if (File.Exists(logoPath))
            {
                var logoResource = new LinkedResource(logoPath, MediaTypeNames.Image.Png)
                {
                    ContentId = "logo-ddl",
                    TransferEncoding = TransferEncoding.Base64
                };

                htmlView.LinkedResources.Add(logoResource);
            }

            message.AlternateViews.Add(htmlView);

            // Para poder responder directo al correo del cliente
            if (!string.IsNullOrWhiteSpace(email))
            {
                message.ReplyToList.Add(new MailAddress(email, nombre));
            }

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                Credentials = new NetworkCredential(_options.User, _options.Password)
            };

            await client.SendMailAsync(message);
        }
    }
}
