using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sso.Api.Data.Entities;

namespace Sso.Api.Tests;

/// <summary>Rules that the database itself enforces.</summary>
public class DatabaseRulesTests(ApiFactory api)
{
    private static string Unique() => Guid.NewGuid().ToString("N");
    private static Tenant NewTenant(string? slug = null) => new() { Slug = slug ?? Unique(), Name = "Tenant" };

    /// <summary>Saves the first rows, then expects the last ones to break the named constraint.</summary>
    private Task AssertRejected(string constraint, object[] valid, Func<object[]> invalid) => api.WithDb(async db =>
    {
        db.AddRange(valid);
        await db.SaveChangesAsync();
        db.AddRange(invalid());

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(constraint, Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    });

    [Fact]
    public Task Provider_account_belongs_to_one_user()
    {
        var key = Unique();
        return api.WithDb(async db =>
        {
            db.Add(new UserLogin { Provider = "google", ProviderKey = key, User = new User() });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            db.Add(new UserLogin { Provider = "google", ProviderKey = key, User = new User() });

            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

            Assert.Equal("pk_user_logins", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
        });
    }

    [Fact]
    public Task Tenant_slug_is_unique()
    {
        var slug = Unique();
        return AssertRejected("ix_tenants_slug", [NewTenant(slug)], () => [NewTenant(slug)]);
    }

    [Fact]
    public Task Role_from_another_tenant_cannot_be_assigned()
    {
        var member = new TenantMember { Tenant = NewTenant(), User = new User() };
        var otherRole = new Role { Name = "Admin", Tenant = NewTenant() };
        return AssertRejected("fk_tenant_member_roles_roles", [member, otherRole], () =>
            [new TenantMemberRole { TenantId = member.TenantId, UserId = member.UserId, RoleId = otherRole.Id }]);
    }

    [Fact]
    public Task Password_email_is_unique_ignoring_case()
    {
        var email = Unique() + "@example.com";
        return AssertRejected("ix_user_passwords_lower_email",
            [new UserPassword { Email = email, PasswordHash = "hash", User = new User() }],
            () => [new UserPassword { Email = email.ToUpperInvariant(), PasswordHash = "hash", User = new User() }]);
    }

    [Fact]
    public Task Sign_up_token_cannot_have_a_user() => AssertRejected("ck_email_tokens_user_id", [], () =>
        [new EmailToken { Purpose = EmailTokenPurpose.SignUp, Email = "a@example.com", TokenHash = Unique(), User = new User() }]);

    [Fact]
    public Task Reset_token_needs_a_user() => AssertRejected("ck_email_tokens_user_id", [], () =>
        [new EmailToken { Purpose = EmailTokenPurpose.PasswordReset, Email = "a@example.com", TokenHash = Unique() }]);

    [Fact]
    public Task Email_token_purpose_survives_a_round_trip() => api.WithDb(async db =>
    {
        var hash = Unique();
        db.Add(new EmailToken { Purpose = EmailTokenPurpose.AddPassword, Email = "a@example.com", TokenHash = hash, User = new User() });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Equal(EmailTokenPurpose.AddPassword, (await db.EmailTokens.SingleAsync(t => t.TokenHash == hash)).Purpose);
    });
}
