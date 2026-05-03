using AuthAPI.DataSource;
using AuthAPI.Entities;

namespace AuthAPI.Repositories
{
    public class UserRepository(AppDbContext context) : BasePublicRepository<User>(context), IUserRepository
    {
        public Task<User?> FindByEmailAsync(string email, CancellationToken ct = default) =>
            base.FindOneAsync(u => u.Email == email, ct);

        public Task<User?> FindByUsernameAsync(string username, CancellationToken ct = default) =>
            base.FindOneAsync(u => u.Username == username, ct);

        public Task<User?> FindByVerificationTokenAsync(string token, CancellationToken ct = default) =>
            base.FindOneAsync(u => u.VerificationToken == token, ct);

        public Task<User?> FindByResetPasswordTokenAsync(string token, CancellationToken ct = default) =>
            base.FindOneAsync(u => u.ResetPasswordToken == token, ct);

        public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
            base.ExistsAsync(u => u.Email == email, ct);

        public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default) =>
            base.ExistsAsync(u => u.Username == username, ct);

        public ValueTask<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
            base.GetByIdAsyncTracked(id, ct);


    }

}
