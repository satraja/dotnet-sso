namespace Sso.Api.Data.Entities;

public enum UserStatus { Active, Disabled, Deleted }

/// <summary>A person who can sign in. Belongs to tenants through <see cref="TenantMember"/>.</summary>
public class User : IHasUpdatedAt
{
    public Guid Id { get; set; }

    /// <summary>Contact information only. Never used to identify or match a user.</summary>
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public UserStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public List<UserLogin> Logins { get; } = [];
    public UserPassword? Password { get; set; }
    public List<TenantMember> Memberships { get; } = [];
}
