using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sso.Api.Data;
using Sso.Api.Data.Entities;

namespace Sso.Api.Auth;

public class UserService(SsoDbContext db)
{
    /// <summary>
    /// Finds the user for a provider account, or creates one on first sign-in.
    /// Returns null if the user may not sign in.
    /// </summary>
    /// <remarks>
    /// Matches on the provider's id only, never on email: provider emails can be unverified.
    /// Does not grant access to any tenant.
    /// </remarks>
    public async Task<User?> SignInAsync(
        string provider, string providerKey, string? email, string? name, CancellationToken ct)
    {
        try
        {
            return await FindOrCreateAsync(provider, providerKey, email, name, ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request created the same login at the same moment, so it exists now.
            db.ChangeTracker.Clear();
            return await FindOrCreateAsync(provider, providerKey, email, name, ct);
        }
    }

    public Task<bool> IsActiveAsync(Guid userId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Id == userId && u.Status == UserStatus.Active, ct);

    private async Task<User?> FindOrCreateAsync(
        string provider, string providerKey, string? email, string? name, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var login = await db.UserLogins.Include(l => l.User)
            .SingleOrDefaultAsync(l => l.Provider == provider && l.ProviderKey == providerKey, ct);

        if (login is null)
        {
            login = new UserLogin { Provider = provider, ProviderKey = providerKey, User = new User() };
            db.UserLogins.Add(login);
        }
        else if (login.User.Status != UserStatus.Active)
        {
            return null;
        }

        login.LastLoginAt = now;
        login.User.LastLoginAt = now;
        login.User.Email = email ?? login.User.Email;
        login.User.DisplayName = name ?? login.User.DisplayName;
        await db.SaveChangesAsync(ct);
        return login.User;
    }
}
