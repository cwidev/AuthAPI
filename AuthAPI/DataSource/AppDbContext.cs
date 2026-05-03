using AuthAPI.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthAPI.DataSource
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            // ── Users ────────────────────────────────────────────────
            b.Entity<User>(e =>
            {
                e.ToTable("users");
                e.HasKey(x => x.Id);
                e.Property(x => x.PublicId);
                e.HasIndex(x => x.PublicId).IsUnique();
                e.HasIndex(x => x.Username).IsUnique();
                e.HasIndex(x => x.Email).IsUnique();
                e.HasIndex(x => x.VerificationToken);
                e.HasIndex(x => x.ResetPasswordToken);
                e.Property(x => x.Username).HasMaxLength(200);
                e.Property(x => x.Email).HasMaxLength(200);
                e.Property(x => x.Password).HasMaxLength(200);
                e.Property(x => x.Language).HasMaxLength(6);
                e.Property(x => x.LastLoginIp).HasMaxLength(45);
                e.Property(x => x.LastLoginAgent).HasMaxLength(256);
                e.Property(x => x.VerificationToken).HasMaxLength(64);
                e.Property(x => x.ResetPasswordToken).HasMaxLength(256);
                e.Property(x => x.Platform).HasMaxLength(20);
            });

            // ── Refresh Tokens ───────────────────────────────────────
            b.Entity<RefreshToken>(e =>
            {
                e.ToTable("refresh_tokens");
                e.HasKey(x => x.Id);
                e.Property(x => x.TokenHash).HasMaxLength(512);
                e.Property(x => x.IpAddress).HasMaxLength(45);
                e.Property(x => x.UserAgent).HasMaxLength(256);
                e.HasIndex(x => x.UserId);
                e.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}