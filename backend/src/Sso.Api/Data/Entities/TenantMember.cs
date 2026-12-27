namespace Sso.Api.Data.Entities;

/// <summary>A user's membership of a tenant.</summary>
public class TenantMember
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public User User { get; set; } = null!;
    public List<TenantMemberRole> MemberRoles { get; } = [];
}
