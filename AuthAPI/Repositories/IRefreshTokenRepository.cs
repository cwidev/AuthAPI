using AuthAPI.Entities;

namespace AuthAPI.Repositories
{
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> FindByTokenAsync(string tokenHash, CancellationToken ct = default);
        Task<RefreshToken> AddAsync(RefreshToken entity, CancellationToken ct = default);
        Task<int> RemoveAsync(RefreshToken entity, CancellationToken ct = default);
        Task DeleteByUserIdAsync(int userId, CancellationToken ct = default);
    }
}
