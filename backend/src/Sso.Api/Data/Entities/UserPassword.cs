namespace Sso.Api.Data.Entities;

/// <summary>
/// Lets a user sign in with an email and password. A row exists only once the email is verified.
/// Not used yet: see design/database/README.md, "Ways to sign in".
/// </summary>
public class UserPassword : IHasUpdatedAt
{
    public Guid UserId { get; set; }

    /// <summary>The sign-in name. Separate from <see cref="User.Email"/>, which is contact information.</summary>
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public DateTimeOffset PasswordChangedAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
