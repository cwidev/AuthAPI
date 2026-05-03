namespace AuthAPI.Entities
{
    public class RefreshToken : IEntity
    {
        public int Id { get; set; }

        // Stored as HASHED token (not raw token)
        public string TokenHash { get; set; } = string.Empty;

        // Foreign key (required for DB relationship & queries)
        public int UserId { get; set; }

        // Navigation property (optional but useful for EF Core)
        public User User { get; set; } = null!;

        // Session / device tracking (important for web + mobile)
        public string? DeviceId { get; set; }
        public string? UserAgent { get; set; }
        public string? IpAddress { get; set; }

        // Lifecycle
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }

        // Revocation (instead of immediate delete — more flexible)
        public bool IsRevoked { get; set; }
        public DateTime? RevokedAt { get; set; }
    }
}
