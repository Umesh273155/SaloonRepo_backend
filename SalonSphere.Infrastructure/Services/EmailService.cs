using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task SendEmailAsync(string toEmail,string subject,string htmlMessage)
        {
            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(_settings.DisplayName,_settings.Email));

            email.To.Add(MailboxAddress.Parse(toEmail));

            email.Subject = subject;

            email.Body = new BodyBuilder
            {
                HtmlBody = htmlMessage
            }.ToMessageBody();

            using var smtp = new SmtpClient();

            smtp.Timeout = 30000;

            try
            {
                //Console.WriteLine($"SMTP Host: {_settings.Host}");
                //Console.WriteLine($"SMTP Port: {_settings.Port}");
                await smtp.ConnectAsync(_settings.Host,_settings.Port,SecureSocketOptions.StartTls);
                //Console.WriteLine("SMTP Connected Successfully");
                await smtp.AuthenticateAsync(_settings.Email,_settings.Password.Trim().Replace(" ", ""));
                //Console.WriteLine("SMTP Authentication Successful");
                await smtp.SendAsync(email);
                Console.WriteLine("Email Sent Successfully");
            }
            catch(Exception ex)
            {
                Console.WriteLine($"SMTP Error Type: {ex.GetType().Name}");
                Console.WriteLine($"SMTP Error: {ex.Message}");
                throw;
            }
            finally
            {
                if (smtp.IsConnected)
                {
                    await smtp.DisconnectAsync(true);
                }
            }
        }
    }
}