namespace AuthAPI.Dto.Auth
{
    public record RegisterRequest(string Email, string Username, string Password);
    public record LoginRequest(string EmailOrUsername, string Password);
    public record RefreshTokenRequest(string Token);
    public record ForgotPasswordRequest(string Email);
    public record ResetPasswordRequest(string Token, string NewPassword);
    public record OAuthRequest(string Code, string RedirectUri);
}
