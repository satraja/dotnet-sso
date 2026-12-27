namespace Sso.Api.Data.Entities;

/// <summary>An action the application can check. Defined by the application and added by migrations.</summary>
public class Permission
{
    /// <summary>For example <c>members.manage</c>.</summary>
    public required string Code { get; set; }
    public required string Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
