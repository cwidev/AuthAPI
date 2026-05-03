using AuthAPI.Dto.Auth;
using AuthAPI.Entities;
using AuthAPI.Exceptions;
using AuthAPI.Models.Auth;
using AuthAPI.Repositories;
using AuthAPI.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;

namespace AuthAPI.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _userRepo = new();
        private readonly Mock<IRefreshTokenRepository> _refreshTokenRepo = new();
        private readonly Mock<ITokenService> _tokenService = new();
        private readonly Mock<IEmailService> _emailService = new();
        private readonly Mock<IHttpContextAccessor> _httpContextAccessor = new();
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            _sut = new AuthService(
                _userRepo.Object,
                _refreshTokenRepo.Object,
                _tokenService.Object,
                _emailService.Object,
                _httpContextAccessor.Object);
        }

        // -------------------------
        // RegisterAsync
        // -------------------------

        [Fact]
        public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsConflictException()
        {
            _userRepo.Setup(r => r.EmailExistsAsync("test@test.com", default)).ReturnsAsync(true);

            var act = () => _sut.RegisterAsync(new RegisterRequest("test@test.com", "user1", "Password1"), default);

            await act.Should().ThrowAsync<ConflictException>().WithMessage("Email already in use");
        }

        [Fact]
        public async Task RegisterAsync_WhenUsernameAlreadyExists_ThrowsConflictException()
        {
            _userRepo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);
            _userRepo.Setup(r => r.UsernameExistsAsync("takenuser", default)).ReturnsAsync(true);

            var act = () => _sut.RegisterAsync(new RegisterRequest("new@test.com", "takenuser", "Password1"), default);

            await act.Should().ThrowAsync<ConflictException>().WithMessage("Username already taken");
        }

        [Fact]
        public async Task RegisterAsync_WithValidRequest_CreatesUserAndSendsVerificationEmail()
        {
            _userRepo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);
            _userRepo.Setup(r => r.UsernameExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);
            _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), default)).ReturnsAsync((User u, CancellationToken _) => u);

            var result = await _sut.RegisterAsync(new RegisterRequest("new@test.com", "newuser", "Password1"), default);

            result.Should().BeTrue();
            _emailService.Verify(e => e.SendVerificationEmailAsync(
                "new@test.com", "newuser", It.IsAny<string>(), default), Times.Once);
        }

        // -------------------------
        // LoginAsync
        // -------------------------

        [Fact]
        public async Task LoginAsync_WhenUserNotFound_ThrowsUnauthorizedException()
        {
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

            var act = () => _sut.LoginAsync(new LoginRequest("nobody@test.com", "pass"), default);

            await act.Should().ThrowAsync<UnauthorizedException>();
        }

        [Fact]
        public async Task LoginAsync_WhenAccountIsLockedOut_ThrowsForbiddenException()
        {
            var user = BuildUser(lockoutExpires: DateTime.UtcNow.AddMinutes(10));
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);

            var act = () => _sut.LoginAsync(new LoginRequest("test@test.com", "Password1"), default);

            await act.Should().ThrowAsync<ForbiddenException>().WithMessage("Account locked*");
        }

        [Fact]
        public async Task LoginAsync_WhenPasswordIsWrong_ThrowsUnauthorizedException()
        {
            var user = BuildUser(password: BCrypt.Net.BCrypt.HashPassword("correctpassword"));
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);

            var act = () => _sut.LoginAsync(new LoginRequest("test@test.com", "wrongpassword"), default);

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage("Invalid email or password");
        }

        [Fact]
        public async Task LoginAsync_WhenPasswordIsWrong_IncrementsFailedAttempts()
        {
            var user = BuildUser(password: BCrypt.Net.BCrypt.HashPassword("correct"), failedAttempts: 0);
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);

            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                _sut.LoginAsync(new LoginRequest("test@test.com", "wrong"), default));

            user.FailedAttempts.Should().Be(1);
        }

        [Fact]
        public async Task LoginAsync_WhenEmailNotVerified_ThrowsForbiddenException()
        {
            var password = "Password1";
            var user = BuildUser(password: BCrypt.Net.BCrypt.HashPassword(password), isVerified: false);
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);

            var act = () => _sut.LoginAsync(new LoginRequest("test@test.com", password), default);

            await act.Should().ThrowAsync<ForbiddenException>().WithMessage("Email not verified");
        }

        [Fact]
        public async Task LoginAsync_WithValidCredentials_ReturnsLoginResponseAndTokens()
        {
            var password = "Password1";
            var user = BuildUser(password: BCrypt.Net.BCrypt.HashPassword(password), isVerified: true);
            var expectedTokens = new TokenResult("access-token", "refresh-token");
            var expectedExpiry = DateTime.UtcNow.AddDays(7);

            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);
            _tokenService.Setup(t => t.IssueTokensAsync(user, default)).ReturnsAsync((expectedTokens, expectedExpiry));

            var (loginResponse, tokens) = await _sut.LoginAsync(new LoginRequest("test@test.com", password), default);

            tokens.Should().Be(expectedTokens);
            loginResponse.RefreshTokenExpiry.Should().Be(expectedExpiry);
        }

        [Fact]
        public async Task LoginAsync_WithValidCredentials_ResetsLockoutCounters()
        {
            var password = "Password1";
            var user = BuildUser(
                password: BCrypt.Net.BCrypt.HashPassword(password),
                isVerified: true,
                failedAttempts: 3,
                lastFailedAttempt: DateTime.UtcNow.AddMinutes(-5));

            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);
            _tokenService.Setup(t => t.IssueTokensAsync(user, default))
                .ReturnsAsync((new TokenResult("a", "b"), DateTime.UtcNow.AddDays(7)));

            await _sut.LoginAsync(new LoginRequest("test@test.com", password), default);

            user.FailedAttempts.Should().Be(0);
            user.LastFailedAttempt.Should().BeNull();
            user.LockoutExpires.Should().BeNull();
        }

        // -------------------------
        // RefreshTokenAsync
        // -------------------------

        [Fact]
        public async Task RefreshTokenAsync_WhenTokenNotFound_ThrowsUnauthorizedException()
        {
            _tokenService.Setup(t => t.HashToken(It.IsAny<string>())).Returns("hashed");
            _refreshTokenRepo.Setup(r => r.FindByTokenAsync("hashed", default)).ReturnsAsync((RefreshToken?)null);

            var act = () => _sut.RefreshTokenAsync(new RefreshTokenRequest("invalid-token"), default);

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage("Invalid refresh token");
        }

        [Fact]
        public async Task RefreshTokenAsync_WhenTokenIsExpired_DeletesTokenAndThrowsUnauthorizedException()
        {
            var expiredToken = new RefreshToken { ExpiresAt = DateTime.UtcNow.AddDays(-1), User = BuildUser() };
            _tokenService.Setup(t => t.HashToken(It.IsAny<string>())).Returns("hashed");
            _refreshTokenRepo.Setup(r => r.FindByTokenAsync("hashed", default)).ReturnsAsync(expiredToken);
            _refreshTokenRepo.Setup(r => r.RemoveAsync(expiredToken, default)).ReturnsAsync(1);

            var act = () => _sut.RefreshTokenAsync(new RefreshTokenRequest("expired-token"), default);

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage("Refresh token expired");
            _refreshTokenRepo.Verify(r => r.RemoveAsync(expiredToken, default), Times.Once);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithValidToken_RotatesTokenAndReturnsNew()
        {
            var user = BuildUser();
            var storedToken = new RefreshToken { ExpiresAt = DateTime.UtcNow.AddDays(7), User = user };
            var newTokens = new TokenResult("new-access", "new-refresh");
            var newExpiry = DateTime.UtcNow.AddDays(7);

            _tokenService.Setup(t => t.HashToken(It.IsAny<string>())).Returns("hashed");
            _refreshTokenRepo.Setup(r => r.FindByTokenAsync("hashed", default)).ReturnsAsync(storedToken);
            _refreshTokenRepo.Setup(r => r.RemoveAsync(storedToken, default)).ReturnsAsync(1);
            _tokenService.Setup(t => t.IssueTokensAsync(user, default)).ReturnsAsync((newTokens, newExpiry));

            var (tokens, expiry) = await _sut.RefreshTokenAsync(new RefreshTokenRequest("valid-token"), default);

            tokens.Should().Be(newTokens);
            expiry.Should().Be(newExpiry);
            _refreshTokenRepo.Verify(r => r.RemoveAsync(storedToken, default), Times.Once);
        }

        // -------------------------
        // ForgotPasswordAsync
        // -------------------------

        [Fact]
        public async Task ForgotPasswordAsync_WhenEmailNotFound_ReturnsSilentlyWithoutSendingEmail()
        {
            _userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

            await _sut.ForgotPasswordAsync("ghost@test.com", default);

            _emailService.Verify(e => e.SendPasswordResetEmailAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), default), Times.Never);
        }

        [Fact]
        public async Task ForgotPasswordAsync_WhenEmailExists_SendsResetEmail()
        {
            var user = BuildUser();
            _userRepo.Setup(r => r.FindByEmailAsync("test@test.com", default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);

            await _sut.ForgotPasswordAsync("test@test.com", default);

            _emailService.Verify(e => e.SendPasswordResetEmailAsync(
                user.Email, user.Username, It.IsAny<string>(), default), Times.Once);
        }

        // -------------------------
        // ResetPasswordAsync
        // -------------------------

        [Fact]
        public async Task ResetPasswordAsync_WhenTokenIsExpired_ThrowsBadRequestException()
        {
            var user = BuildUser(resetPasswordExpires: DateTime.UtcNow.AddHours(-1));
            _userRepo.Setup(r => r.FindByResetPasswordTokenAsync(It.IsAny<string>(), default)).ReturnsAsync(user);

            var act = () => _sut.ResetPasswordAsync("expired-token", "NewPassword1", default);

            await act.Should().ThrowAsync<BadRequestException>().WithMessage("Reset token has expired");
        }

        [Fact]
        public async Task ResetPasswordAsync_WhenTokenAlreadyUsed_ThrowsBadRequestException()
        {
            var user = BuildUser(resetPasswordExpires: DateTime.UtcNow.AddHours(1), resetPasswordTokenUsed: true);
            _userRepo.Setup(r => r.FindByResetPasswordTokenAsync(It.IsAny<string>(), default)).ReturnsAsync(user);

            var act = () => _sut.ResetPasswordAsync("used-token", "NewPassword1", default);

            await act.Should().ThrowAsync<BadRequestException>().WithMessage("Reset token has already been used");
        }

        [Fact]
        public async Task ResetPasswordAsync_WithValidToken_UpdatesPasswordAndIncrementsTokenVersion()
        {
            var user = BuildUser(resetPasswordExpires: DateTime.UtcNow.AddHours(1), tokenVersion: 0);
            _userRepo.Setup(r => r.FindByResetPasswordTokenAsync(It.IsAny<string>(), default)).ReturnsAsync(user);
            _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);
            _refreshTokenRepo.Setup(r => r.DeleteByUserIdAsync(user.Id, default)).Returns(Task.CompletedTask);

            await _sut.ResetPasswordAsync("valid-token", "NewPassword1", default);

            BCrypt.Net.BCrypt.Verify("NewPassword1", user.Password).Should().BeTrue();
            user.TokenVersion.Should().Be(1);
            user.ResetPasswordTokenUsed.Should().BeTrue();
        }

        // -------------------------
        // Helpers
        // -------------------------

        private static User BuildUser(
            string email = "test@test.com",
            string username = "testuser",
            string password = "Password1",
            bool isVerified = true,
            int failedAttempts = 0,
            DateTime? lastFailedAttempt = null,
            DateTime? lockoutExpires = null,
            DateTime? resetPasswordExpires = null,
            bool resetPasswordTokenUsed = false,
            int tokenVersion = 0) => new()
        {
            Id = 1,
            Email = email,
            Username = username,
            Password = password,
            IsVerified = isVerified,
            FailedAttempts = failedAttempts,
            LastFailedAttempt = lastFailedAttempt,
            LockoutExpires = lockoutExpires,
            ResetPasswordExpires = resetPasswordExpires,
            ResetPasswordTokenUsed = resetPasswordTokenUsed,
            TokenVersion = tokenVersion,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
}
