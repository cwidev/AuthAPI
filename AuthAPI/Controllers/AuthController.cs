using AuthAPI.Dto.Auth;
using AuthAPI.Models.Settings;
using AuthAPI.Models.Auth;
using AuthAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AuthAPI.Controllers
{
    [Route("api/auth")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public class AuthController(
        AuthService authService,
        GoogleOAuthService googleOAuthService,
        IOptions<TokenSettings> tokenOptions
    ) : BaseController
    {
        private readonly TokenSettings tokenSettings = tokenOptions.Value;

        [HttpPost("register")]
        public async Task<ActionResult<bool>> Register([FromBody] RegisterRequest request, CancellationToken ct)
        {
            var result = await authService.RegisterAsync(request, ct);
            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(
            [FromBody] LoginRequest request,
            CancellationToken ct)
        {
            var (loginResponse, tokens) = await authService.LoginAsync(request, ct);
            SetTokenCookies(tokens, loginResponse.RefreshTokenExpiry);
            return Ok(loginResponse);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(
            [FromBody] RefreshTokenRequest request,
            CancellationToken ct)
        {
            var (tokens, refreshExpiry) = await authService.RefreshTokenAsync(request, ct);
            SetTokenCookies(tokens, refreshExpiry);
            return Ok(new { message = "Token successfully refreshed", refreshExpiry });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request, CancellationToken ct)
        {
            await authService.LogoutAsync(request.Token, ct);
            Response.Cookies.Delete("access_token");
            Response.Cookies.Delete("refresh_token");
            return NoContent();
        }

        [HttpGet("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
        {
            await authService.VerifyEmailAsync(token, ct);
            return Ok(new { message = "Email verified successfully" });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
        {
            await authService.ForgotPasswordAsync(request.Email, ct);
            return Ok(new { message = "If that email exists you will receive a reset link" });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            [FromBody] ResetPasswordRequest request,
            CancellationToken ct)
        {
            await authService.ResetPasswordAsync(request.Token, request.NewPassword, ct);
            return Ok(new { message = "Password reset successfully" });
        }

        [HttpPost("oauth-callback")]
        public async Task<IActionResult> OAuthCallback(
            [FromBody] OAuthRequest request,
            CancellationToken ct)
        {
            var result = await googleOAuthService.ExecuteAsync(request.Code, request.RedirectUri, ct);

            if (result is null)
                return Unauthorized(new { message = "Google authentication failed" });

            var (loginResponse, tokens) = result.Value;
            SetTokenCookies(tokens, loginResponse.RefreshTokenExpiry);
            return Ok(loginResponse);
        }

        private void SetTokenCookies(TokenResult tokens, DateTime refreshExpiry)
        {
            Response.Cookies.Append("access_token", tokens.AccessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddMinutes(tokenSettings.AccessTokenExpirationMinutes)
            });

            Response.Cookies.Append("refresh_token", tokens.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = new DateTimeOffset(refreshExpiry)
            });
        }
    }
}
