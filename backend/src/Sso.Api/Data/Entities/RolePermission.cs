namespace Sso.Api.Data.Entities;

/// <summary>Grants a permission to a role.</summary>
public class RolePermission
{
    public Guid RoleId { get; set; }
    public required string PermissionCode { get; set; }

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
