using AuthAPI.Models;

namespace AuthAPI.Dto.Auth
{
    public record LoginResponse(UserData User, DateTime RefreshTokenExpiry);

}
