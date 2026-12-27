namespace Sso.Api.Data.Entities;

/// <summary>An external account linked to a user, identified by provider and provider key.</summary>
public class UserLogin
{
    public required string Provider { get; set; }

    /// <summary>The provider's own, stable ID for the account.</summary>
    public required string ProviderKey { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }

    public User User { get; set; } = null!;
}
