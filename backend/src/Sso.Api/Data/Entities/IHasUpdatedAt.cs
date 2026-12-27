namespace Sso.Api.Data.Entities;

/// <summary>Marks entities whose <c>updated_at</c> is set by <see cref="SsoDbContext"/> on every change.</summary>
public interface IHasUpdatedAt
{
    DateTimeOffset UpdatedAt { get; set; }
}
