using AuthAPI.Entities;

namespace AuthAPI.Repositories
{
    public interface IUserRepository
    {
        Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
        Task<User?> FindByUsernameAsync(string username, CancellationToken ct = default);
        Task<User?> FindByVerificationTokenAsync(string token, CancellationToken ct = default);
        Task<User?> FindByResetPasswordTokenAsync(string token, CancellationToken ct = default);
        Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
        Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
        Task<User> AddAsync(User entity, CancellationToken ct = default);
        Task UpdateAsync(User entity, CancellationToken ct = default);
    }
}
