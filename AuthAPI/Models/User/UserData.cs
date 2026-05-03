using AuthAPI.Entities;

namespace AuthAPI.Models;

public record UserData(
    string Username,
    string Bio,
    string Location,
    string FullPicture,
    DateTime CreatedAt)
{
    public static UserData MapToDto(User user) => new(
        user.Username,
        user.Bio,
        user.Location,
        user.FullPicture,
        user.CreatedAt);
}
