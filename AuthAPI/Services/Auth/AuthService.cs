using AuthAPI.Dto.Auth;
using AuthAPI.Entities;
using AuthAPI.Exceptions;
using AuthAPI.Models;
using AuthAPI.Models.Auth;
using AuthAPI.Repositories;
using System.Security.Cryptography;

namespace AuthAPI.Services
{
    public class AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        IEmailService emailService,
        IHttpContextAccessor httpContextAccessor)
    {
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 15;

        private string? IpAddress =>
            httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        private string? UserAgent =>
            httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

        public async Task<bool> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            if (await userRepository.EmailExistsAsync(request.Email, ct))
                throw new ConflictException("Email already in use");

            if (await userRepository.UsernameExistsAsync(request.Username, ct))
                throw new ConflictException("Username already taken");

            var user = new User
            {
                Email = request.Email.ToLower().Trim(),
                Username = request.Username.Trim(),
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                VerificationToken = GenerateSecureToken(),
                VerificationTokenExpires = DateTime.UtcNow.AddHours(24),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await userRepository.AddAsync(user, ct);

            await emailService.SendVerificationEmailAsync(user.Email, user.Username, user.VerificationToken, ct);

            return true;
        }

        public async Task<(LoginResponse, TokenResult)> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var user = await userRepository.FindByEmailAsync(request.EmailOrUsername, ct)
                ?? throw new UnauthorizedException("Invalid email or password");

            if (IsLockedOut(user))
                throw new ForbiddenException($"Account locked. Try again after {user.LockoutExpires:HH:mm} UTC");

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
            {
                await RecordFailedAttemptAsync(user, ct);
                throw new UnauthorizedException("Invalid email or password");
            }

            if (!user.IsVerified)
                throw new ForbiddenException("Email not verified");

            user.FailedAttempts = 0;
            user.LastFailedAttempt = null;
            user.LockoutExpires = null;
            user.LastLogin = DateTime.UtcNow;
            user.LastLoginIp = IpAddress;
            user.LastLoginAgent = UserAgent;
            user.UpdatedAt = DateTime.UtcNow;

            await userRepository.UpdateAsync(user, ct);

            var (tokens, refreshExpiry) = await tokenService.IssueTokensAsync(user, ct);
            return (new LoginResponse(UserData.MapToDto(user), refreshExpiry), tokens);
        }

        public async Task<(TokenResult, DateTime)> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct = default)
        {
            var tokenHash = tokenService.HashToken(request.Token);
            var storedToken = await refreshTokenRepository.FindByTokenAsync(tokenHash, ct)
                ?? throw new UnauthorizedException("Invalid refresh token");

            if (storedToken.ExpiresAt < DateTime.UtcNow)
            {
                await refreshTokenRepository.RemoveAsync(storedToken, ct);
                throw new UnauthorizedException("Refresh token expired");
            }

            await refreshTokenRepository.RemoveAsync(storedToken, ct);

            return await tokenService.IssueTokensAsync(storedToken.User, ct);
        }

        public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
        {
            var storedToken = await refreshTokenRepository.FindByTokenAsync(
                tokenService.HashToken(refreshToken), ct);

            if (storedToken != null)
                await refreshTokenRepository.RemoveAsync(storedToken, ct);
        }

        public async Task VerifyEmailAsync(string token, CancellationToken ct = default)
        {
            var user = await userRepository.FindByVerificationTokenAsync(token, ct)
                ?? throw new BadRequestException("Invalid verification token");

            if (user.VerificationTokenExpires < DateTime.UtcNow)
                throw new BadRequestException("Verification token has expired");

            if (user.IsVerified)
                throw new BadRequestException("Email already verified");

            user.IsVerified = true;
            user.VerificationToken = null;
            user.VerificationTokenExpires = null;
            user.UpdatedAt = DateTime.UtcNow;

            await userRepository.UpdateAsync(user, ct);
        }

        public async Task ForgotPasswordAsync(string email, CancellationToken ct = default)
        {
            var user = await userRepository.FindByEmailAsync(email, ct);

            // Always return without error — don't reveal whether email exists
            if (user is null) return;

            user.ResetPasswordToken = GenerateSecureToken();
            user.ResetPasswordExpires = DateTime.UtcNow.AddHours(1);
            user.ResetPasswordTokenUsed = false;
            user.UpdatedAt = DateTime.UtcNow;

            await userRepository.UpdateAsync(user, ct);

            await emailService.SendPasswordResetEmailAsync(user.Email, user.Username, user.ResetPasswordToken, ct);
        }

        public async Task ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default)
        {
            var user = await userRepository.FindByResetPasswordTokenAsync(token, ct)
                ?? throw new BadRequestException("Invalid reset token");

            if (user.ResetPasswordExpires < DateTime.UtcNow)
                throw new BadRequestException("Reset token has expired");

            if (user.ResetPasswordTokenUsed)
                throw new BadRequestException("Reset token has already been used");

            user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.ResetPasswordToken = null;
            user.ResetPasswordExpires = null;
            user.ResetPasswordTokenUsed = true;
            user.TokenVersion++;
            user.UpdatedAt = DateTime.UtcNow;

            await userRepository.UpdateAsync(user, ct);

            await refreshTokenRepository.DeleteByUserIdAsync(user.Id, ct);
        }

        private bool IsLockedOut(User user) =>
            user.LockoutExpires.HasValue && user.LockoutExpires > DateTime.UtcNow;

        private async Task RecordFailedAttemptAsync(User user, CancellationToken ct)
        {
            user.FailedAttempts++;
            user.LastFailedAttempt = DateTime.UtcNow;

            if (user.FailedAttempts >= MaxFailedAttempts)
                user.LockoutExpires = DateTime.UtcNow.AddMinutes(LockoutMinutes);

            user.UpdatedAt = DateTime.UtcNow;
            await userRepository.UpdateAsync(user, ct);
        }

        private static string GenerateSecureToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}
