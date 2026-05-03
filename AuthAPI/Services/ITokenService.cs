using AuthAPI.Entities;
using AuthAPI.Models.Auth;

namespace AuthAPI.Services
{
    public interface ITokenService
    {
        Task<(TokenResult, DateTime)> IssueTokensAsync(User user, CancellationToken ct);
        string HashToken(string token);
    }
}
