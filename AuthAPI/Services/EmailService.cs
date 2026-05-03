using AuthAPI.Models.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AuthAPI.Services
{
    public class EmailService(
        IOptions<EmailSettings> options,
        ILogger<EmailService> logger) : IEmailService
    {
        private readonly EmailSettings _settings = options.Value;

        public Task SendVerificationEmailAsync(string to, string username, string token, CancellationToken ct = default)
        {
            var verifyUrl = $"{_settings.BaseUrl}/verify-email?token={Uri.EscapeDataString(token)}";

            var body = $"""
                <h2>Welcome, {username}!</h2>
                <p>Please verify your email address to activate your account.</p>
                <p>
                  <a href="{verifyUrl}"
                     style="background:#6366f1;color:#fff;padding:12px 24px;border-radius:6px;text-decoration:none;font-weight:bold">
                    Verify Email
                  </a>
                </p>
                <p>This link expires in <strong>24 hours</strong>.</p>
                <p>If you didn't create an account, you can safely ignore this email.</p>
                """;

            return SendAsync(to, "Verify your account", body, ct);
        }

        public Task SendPasswordResetEmailAsync(string to, string username, string token, CancellationToken ct = default)
        {
            var resetUrl = $"{_settings.BaseUrl}/reset-password?token={Uri.EscapeDataString(token)}";

            var body = $"""
                <h2>Reset your password, {username}</h2>
                <p>We received a request to reset your password.</p>
                <p>
                  <a href="{resetUrl}"
                     style="background:#6366f1;color:#fff;padding:12px 24px;border-radius:6px;text-decoration:none;font-weight:bold">
                    Reset Password
                  </a>
                </p>
                <p>This link expires in <strong>1 hour</strong>.</p>
                <p>If you didn't request a password reset, you can safely ignore this email.</p>
                """;

            return SendAsync(to, "Reset your password", body, ct);
        }

        private async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };

            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls, ct);
                await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);
                await client.SendAsync(message, ct);
                await client.DisconnectAsync(true, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send email to {To} with subject '{Subject}'", to, subject);
                throw;
            }
        }
    }
}
