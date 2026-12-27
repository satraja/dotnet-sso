namespace Sso.Api.Data.Entities;

/// <summary>A named set of permissions. Every role belongs to exactly one tenant.</summary>
public class Role : IHasUpdatedAt
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    /// <summary>True for default roles, which tenants cannot edit or remove.</summary>
    public bool IsSystem { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public List<RolePermission> RolePermissions { get; } = [];
}
