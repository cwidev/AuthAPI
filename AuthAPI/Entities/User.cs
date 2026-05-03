namespace AuthAPI.Entities
{
    public class User : IPublicEntity
    {
        public int Id { get; set; }
        public Guid PublicId { get; set; } = Guid.NewGuid();
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public int FailedAttempts { get; set; } = 0;
        public DateTime? LastFailedAttempt { get; set; }
        public DateTime? LockoutExpires { get; set; }
        public string? VerificationToken { get; set; }
        public DateTime? VerificationTokenExpires { get; set; }
        public string? ResetPasswordToken { get; set; }
        public DateTime? ResetPasswordExpires { get; set; }
        public bool ResetPasswordTokenUsed { get; set; } = false;
        public DateTime? LastResendAt { get; set; }
        public bool IsVerified { get; set; } = false;
        public DateTime? LastLogin { get; set; }
        public string? LastLoginIp { get; set; }
        public string? LastLoginAgent { get; set; }
        public int TokenVersion { get; set; } = 0;
        public string Location { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string FullPicture { get; set; } = string.Empty;
        public string Avatar { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
