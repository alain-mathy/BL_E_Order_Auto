using BL_E_Order_Auto.Shared.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace BL_E_Order_Auto.Services
{
    public class ServerMigaduEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public ServerMigaduEmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailWithAttachmentAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            byte[]? attachmentBytes = null,
            string? attachmentFileName = null)
        {
            string host = _configuration["EmailSettings:Host"] ?? "smtp.migadu.com";
            int port = int.TryParse(_configuration["EmailSettings:Port"], out int parsedPort) ? parsedPort : 587;
            string username = _configuration["EmailSettings:Username"]
                ?? throw new InvalidOperationException("EmailSettings:Username is missing.");
            string password = _configuration["EmailSettings:Password"]
                ?? throw new InvalidOperationException("EmailSettings:Password is missing.");
            string fromAddress = _configuration["EmailSettings:From"] ?? username;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Collect & Go", fromAddress));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = htmlBody
            };

            if (attachmentBytes != null && !string.IsNullOrWhiteSpace(attachmentFileName))
            {
                builder.Attachments.Add(attachmentFileName, attachmentBytes, ContentType.Parse("application/pdf"));
            }

            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            var secureSocket = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

            await client.ConnectAsync(host, port, secureSocket);
            await client.AuthenticateAsync(username, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
