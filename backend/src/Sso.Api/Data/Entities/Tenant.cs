namespace Sso.Api.Data.Entities;

public enum TenantStatus { Active, Suspended }

/// <summary>A customer organization.</summary>
public class Tenant : IHasUpdatedAt
{
    public Guid Id { get; set; }

    /// <summary>Unique, URL-friendly name. Can change, so never derive schema names from it.</summary>
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public TenantStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<TenantMember> Members { get; } = [];
    public List<Role> Roles { get; } = [];
}
