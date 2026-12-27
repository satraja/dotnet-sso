namespace Sso.Api.Data.Entities;

/// <summary>Assigns a role to a tenant member. Both must belong to the same tenant.</summary>
public class TenantMemberRole
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public TenantMember Member { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
