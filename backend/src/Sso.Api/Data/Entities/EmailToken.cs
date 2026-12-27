namespace Sso.Api.Data.Entities;

public enum EmailTokenPurpose { SignUp, AddPassword, PasswordReset }

/// <summary>
/// A single-use link sent by email. Not used yet: see design/database/README.md, "Ways to sign in".
/// </summary>
public class EmailToken
{
    public Guid Id { get; set; }
    public EmailTokenPurpose Purpose { get; set; }
    public required string Email { get; set; }

    /// <summary>Null only for sign-up, because the user does not exist yet.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Hash of the token in the link. The token itself is never stored.</summary>
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User? User { get; set; }
}
