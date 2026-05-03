using AuthAPI.Dto.Auth;
using AuthAPI.Entities;
using AuthAPI.Models;
using AuthAPI.Models.Auth;
using AuthAPI.Models.Settings;
using AuthAPI.Repositories;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AuthAPI.Services
{
    public class GoogleOAuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        IHttpClientFactory httpClientFactory,
        IOptions<GoogleOAuthSettings> googleOptions,
        IHttpContextAccessor httpContextAccessor,
        ILogger<GoogleOAuthService> logger)
    {
        private string? IpAddress =>
            httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

        public async Task<(LoginResponse, TokenResult)?> ExecuteAsync(
            string code,
            string redirectUri,
            CancellationToken ct = default)
        {
            var accessToken = await GetGoogleTokenAsync(code, redirectUri);
            if (accessToken is null)
            {
                logger.LogError("Google token exchange failed for redirectUri {RedirectUri}", redirectUri);
                return null;
            }

            var userData = await GetUserInfoAsync(accessToken, ct);
            if (userData?.Email == null)
            {
                logger.LogError("Failed to retrieve user info from Google");
                return null;
            }

            string email = userData.Email.Trim().ToLowerInvariant();
            var found = await userRepository.FindByEmailAsync(email, ct);
            User user;

            if (found == null)
            {
                user = new User
                {
                    Email = email,
                    Password = string.Empty,
                    Username = await GenerateUsernameAsync(userData.Name ?? "user", ct),
                    Language = userData.Locale ?? "en",
                    FailedAttempts = 0,
                    TokenVersion = 0,
                    LastLogin = null,
                    LastLoginIp = string.Empty,
                    LastLoginAgent = string.Empty,
                    LockoutExpires = null,
                    VerificationToken = null,
                    IsVerified = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };
                await userRepository.AddAsync(user, ct);
            }
            else
            {
                user = found;
            }

            user.LastLogin = DateTime.UtcNow;
            user.LastLoginIp = IpAddress;
            user.LastLoginAgent = "google-oauth";
            await userRepository.UpdateAsync(user, ct);

            var (tokens, refreshExpiry) = await tokenService.IssueTokensAsync(user, ct);
            return (new LoginResponse(UserData.MapToDto(user), refreshExpiry), tokens);
        }

        private async Task<string?> GetGoogleTokenAsync(string code, string redirectUri)
        {
            var settings = googleOptions.Value;
            var body = new FormUrlEncodedContent([
                new KeyValuePair<string, string>("code", code),
                new KeyValuePair<string, string>("client_id", settings.ClientId),
                new KeyValuePair<string, string>("client_secret", settings.ClientSecret),
                new KeyValuePair<string, string>("redirect_uri", redirectUri),
                new KeyValuePair<string, string>("grant_type", "authorization_code"),
            ]);

            var client = httpClientFactory.CreateClient();
            var response = await client.PostAsync(settings.TokenEndpoint, body);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            return json.GetProperty("access_token").GetString();
        }

        private async Task<GoogleUserInfo?> GetUserInfoAsync(string accessToken, CancellationToken ct)
        {
            var client = httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.GetAsync(
                "https://www.googleapis.com/oauth2/v3/userinfo", ct);

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<GoogleUserInfo>(cancellationToken: ct);
        }

        private async Task<string> GenerateUsernameAsync(string name, CancellationToken ct)
        {
            var candidate = name;
            for (int i = 0; i < 100; i++)
            {
                if (!await userRepository.UsernameExistsAsync(candidate, ct))
                    return candidate;
                candidate = $"{name}_{i}";
            }
            return $"{name}_{Guid.NewGuid():N}"[..20];
        }
    }
}
