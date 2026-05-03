using AuthAPI.DataSource;
using AuthAPI.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthAPI.Repositories
{
    public class RefreshTokenRepository(AppDbContext context) : BaseRepository<RefreshToken>(context), IRefreshTokenRepository
    {
        public Task<RefreshToken?> FindByTokenAsync(string tokenHash, CancellationToken ct = default) =>
            base.Query()
                .Include(rt => rt.User)
                .SingleOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        public async Task DeleteByUserIdAsync(int userId, CancellationToken ct = default)
        {
            var tokens = await base.Query()
                .Where(rt => rt.UserId == userId)
                .ToListAsync(ct);

            if (tokens.Count == 0)
                return;

            Context.RemoveRange(tokens);
            await Context.SaveChangesAsync(ct);
        }
    }
}
