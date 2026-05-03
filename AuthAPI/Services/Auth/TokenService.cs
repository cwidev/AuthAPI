using AuthAPI.Entities;
using AuthAPI.Models.Auth;
using AuthAPI.Models.Settings;
using AuthAPI.Repositories;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace AuthAPI.Services
{
    public class TokenService(
        IOptions<TokenSettings> options,
        IRefreshTokenRepository refreshTokenRepository,
        IHttpContextAccessor httpContextAccessor) : ITokenService
    {
        private readonly TokenSettings _settings = options.Value;

        private string? IpAddress =>
            httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        private string? UserAgent =>
            httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

        public async Task<(TokenResult, DateTime)> IssueTokensAsync(User user, CancellationToken ct)
        {
            var refreshExpiry = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpirationDays);
            var refreshToken = GenerateRefreshToken();

            await refreshTokenRepository.AddAsync(new RefreshToken
            {
                TokenHash = HashToken(refreshToken),
                ExpiresAt = refreshExpiry,
                UserId = user.Id,
                User = user,
                IpAddress = IpAddress,
                UserAgent = UserAgent
            }, ct);

            return (new TokenResult(GenerateAccessToken(user), refreshToken), refreshExpiry);
        }

        public string GenerateAccessToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("public_id", user.PublicId.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("token_version", user.TokenVersion.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string HashToken(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }

        private static string GenerateRefreshToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}
