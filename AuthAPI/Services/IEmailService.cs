namespace AuthAPI.Services
{
    public interface IEmailService
    {
        Task SendVerificationEmailAsync(string to, string username, string token, CancellationToken ct = default);
        Task SendPasswordResetEmailAsync(string to, string username, string token, CancellationToken ct = default);
    }
}
