using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;

namespace PriceTracker.Services.Email
{
    public class MailKitEmailSender(IConfiguration configuration) : IEmailSender
    {
        private readonly IConfiguration _configuration = configuration;
        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Price Tracker Бот", "robot@pricetracker.local"));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = subject;

            message.Body = new TextPart("html") { Text = body };

            using var client = new SmtpClient();

            string host = _configuration["EmailSettings:Host"] ?? "localhost";
            int port = int.Parse(_configuration["EmailSettings:Port"] ?? "1025");

            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.None);//для реальной почты MailKit.Security.SecureSocketOptions.Auto
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
