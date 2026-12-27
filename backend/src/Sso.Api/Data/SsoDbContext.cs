using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Sso.Api.Data.Entities;

namespace Sso.Api.Data;

/// <summary>
/// Central sign-in and tenant data (schema <c>cauvery</c>). Business tables do not belong here:
/// see design/database/README.md, "Tenant isolation".
/// </summary>
public class SsoDbContext(DbContextOptions<SsoDbContext> options) : DbContext(options)
{
    public const string Schema = "cauvery";
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<User> Users => Set<User>();
    public DbSet<UserLogin> UserLogins => Set<UserLogin>();
    public DbSet<UserPassword> UserPasswords => Set<UserPassword>();
    public DbSet<EmailToken> EmailTokens => Set<EmailToken>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantMember> TenantMembers => Set<TenantMember>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<TenantMemberRole> TenantMemberRoles => Set<TenantMemberRole>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);

        // The indexes on lower(email) and lower(name) are SQL in the first migration,
        // because EF Core cannot describe an index on an expression.
        model.Entity<User>(e =>
        {
            e.ToTable("users", t =>
            {
                t.HasCheckConstraint("ck_users_status", "status IN ('active', 'disabled', 'deleted')");
                t.HasCheckConstraint("ck_users_deleted_at", "(status = 'deleted') = (deleted_at IS NOT NULL)");
            });
            e.Property(x => x.Id).HasDefaultValueSql("uuidv7()");
            StoreAsText(e.Property(x => x.Status)).HasDefaultValue(UserStatus.Active);
        });

        model.Entity<UserLogin>(e =>
        {
            e.ToTable("user_logins");
            e.HasKey(x => new { x.Provider, x.ProviderKey });
            e.HasOne(x => x.User).WithMany(x => x.Logins).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<UserPassword>(e =>
        {
            e.ToTable("user_passwords", t =>
                t.HasCheckConstraint("ck_user_passwords_failed_attempts", "failed_attempts >= 0"));
            e.HasKey(x => x.UserId);
            e.Property(x => x.PasswordChangedAt).HasDefaultValueSql("now()");
            e.Property(x => x.FailedAttempts).HasDefaultValue(0);
            e.HasOne(x => x.User).WithOne(x => x.Password).HasForeignKey<UserPassword>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<EmailToken>(e =>
        {
            e.ToTable("email_tokens", t =>
            {
                t.HasCheckConstraint("ck_email_tokens_purpose",
                    "purpose IN ('sign_up', 'add_password', 'password_reset')");
                t.HasCheckConstraint("ck_email_tokens_user_id", "(purpose = 'sign_up') = (user_id IS NULL)");
            });
            e.Property(x => x.Id).HasDefaultValueSql("uuidv7()");
            StoreAsText(e.Property(x => x.Purpose));
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Tenant>(e =>
        {
            e.ToTable("tenants", t =>
                t.HasCheckConstraint("ck_tenants_status", "status IN ('active', 'suspended')"));
            e.Property(x => x.Id).HasDefaultValueSql("uuidv7()");
            e.HasIndex(x => x.Slug).IsUnique();
            StoreAsText(e.Property(x => x.Status)).HasDefaultValue(TenantStatus.Active);
        });

        model.Entity<TenantMember>(e =>
        {
            e.ToTable("tenant_members");
            e.HasKey(x => new { x.TenantId, x.UserId });
            e.HasOne(x => x.Tenant).WithMany(x => x.Members).HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(x => x.Memberships).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Role>(e =>
        {
            e.ToTable("roles");
            e.Property(x => x.Id).HasDefaultValueSql("uuidv7()");
            e.Property(x => x.IsSystem).HasDefaultValue(false);
            e.HasOne(x => x.Tenant).WithMany(x => x.Roles).HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Permission>(e =>
        {
            e.ToTable("permissions");
            e.HasKey(x => x.Code);
        });

        model.Entity<RolePermission>(e =>
        {
            e.ToTable("role_permissions");
            e.HasKey(x => new { x.RoleId, x.PermissionCode });
            e.HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionCode)
                .OnDelete(DeleteBehavior.NoAction);
        });

        model.Entity<TenantMemberRole>(e =>
        {
            e.ToTable("tenant_member_roles");
            e.HasKey(x => new { x.TenantId, x.UserId, x.RoleId });
            e.HasOne(x => x.Member).WithMany(x => x.MemberRoles)
                .HasForeignKey(x => new { x.TenantId, x.UserId })
                .OnDelete(DeleteBehavior.Cascade);
            // Including tenant_id stops a tenant from using another tenant's role.
            e.HasOne(x => x.Role).WithMany()
                .HasForeignKey(x => new { x.TenantId, x.RoleId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.NoAction);
        });

        ApplyConventions(model);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetUpdatedAt();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        SetUpdatedAt();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    private void SetUpdatedAt()
    {
        foreach (var entry in ChangeTracker.Entries<IHasUpdatedAt>().Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static PropertyBuilder<TEnum> StoreAsText<TEnum>(PropertyBuilder<TEnum> property)
        where TEnum : struct, Enum =>
        property.HasConversion(new ValueConverter<TEnum, string>(
            v => JsonNamingPolicy.SnakeCaseLower.ConvertName(v.ToString()),
            v => Enum.Parse<TEnum>(v.Replace("_", ""), true)));

    /// <summary>snake_case names everywhere, and now() as the default for created_at and updated_at.</summary>
    private static void ApplyConventions(ModelBuilder model)
    {
        foreach (var entity in model.Model.GetEntityTypes())
        {
            var table = entity.GetTableName()!;

            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
                if (property.Name is "CreatedAt" or nameof(IHasUpdatedAt.UpdatedAt))
                    model.Entity(entity.ClrType).Property(property.Name).HasDefaultValueSql("now()");
            }

            string Columns(IEnumerable<IMutablePropertyBase> properties) =>
                string.Join("_", properties.OfType<IMutableProperty>().Select(p => p.GetColumnName()));

            foreach (var key in entity.GetKeys())
                key.SetName(key.IsPrimaryKey() ? $"pk_{table}" : $"ak_{table}_{Columns(key.Properties)}");
            foreach (var foreignKey in entity.GetForeignKeys())
                foreignKey.SetConstraintName($"fk_{table}_{foreignKey.PrincipalEntityType.GetTableName()}");
            foreach (var index in entity.GetIndexes())
                index.SetDatabaseName($"ix_{table}_{Columns(index.Properties)}");
        }
    }
}
