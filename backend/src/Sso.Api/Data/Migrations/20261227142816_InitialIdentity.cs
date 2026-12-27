using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sso.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261227142816_InitialIdentity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "cauvery");

        migrationBuilder.CreateTable(
            name: "permissions",
            schema: "cauvery",
            columns: table => new
            {
                code = table.Column<string>(type: "text", nullable: false),
                description = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_permissions", x => x.code);
            });

        migrationBuilder.CreateTable(
            name: "tenants",
            schema: "cauvery",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                slug = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                status = table.Column<string>(type: "text", nullable: false, defaultValue: "active"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenants", x => x.id);
                table.CheckConstraint("ck_tenants_status", "status IN ('active', 'suspended')");
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "cauvery",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                email = table.Column<string>(type: "text", nullable: true),
                display_name = table.Column<string>(type: "text", nullable: true),
                status = table.Column<string>(type: "text", nullable: false, defaultValue: "active"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
                table.CheckConstraint("ck_users_deleted_at", "(status = 'deleted') = (deleted_at IS NOT NULL)");
                table.CheckConstraint("ck_users_status", "status IN ('active', 'disabled', 'deleted')");
            });

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "cauvery",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                is_system = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_roles", x => x.id);
                table.UniqueConstraint("ak_roles_tenant_id_id", x => new { x.tenant_id, x.id });
                table.ForeignKey(
                    name: "fk_roles_tenants",
                    column: x => x.tenant_id,
                    principalSchema: "cauvery",
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "email_tokens",
            schema: "cauvery",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                purpose = table.Column<string>(type: "text", nullable: false),
                email = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                token_hash = table.Column<string>(type: "text", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_email_tokens", x => x.id);
                table.CheckConstraint("ck_email_tokens_purpose", "purpose IN ('sign_up', 'add_password', 'password_reset')");
                table.CheckConstraint("ck_email_tokens_user_id", "(purpose = 'sign_up') = (user_id IS NULL)");
                table.ForeignKey(
                    name: "fk_email_tokens_users",
                    column: x => x.user_id,
                    principalSchema: "cauvery",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "tenant_members",
            schema: "cauvery",
            columns: table => new
            {
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_members", x => new { x.tenant_id, x.user_id });
                table.ForeignKey(
                    name: "fk_tenant_members_tenants",
                    column: x => x.tenant_id,
                    principalSchema: "cauvery",
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_tenant_members_users",
                    column: x => x.user_id,
                    principalSchema: "cauvery",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_logins",
            schema: "cauvery",
            columns: table => new
            {
                provider = table.Column<string>(type: "text", nullable: false),
                provider_key = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_logins", x => new { x.provider, x.provider_key });
                table.ForeignKey(
                    name: "fk_user_logins_users",
                    column: x => x.user_id,
                    principalSchema: "cauvery",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_passwords",
            schema: "cauvery",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "text", nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: false),
                password_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                failed_attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_passwords", x => x.user_id);
                table.CheckConstraint("ck_user_passwords_failed_attempts", "failed_attempts >= 0");
                table.ForeignKey(
                    name: "fk_user_passwords_users",
                    column: x => x.user_id,
                    principalSchema: "cauvery",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "role_permissions",
            schema: "cauvery",
            columns: table => new
            {
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                permission_code = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_role_permissions", x => new { x.role_id, x.permission_code });
                table.ForeignKey(
                    name: "fk_role_permissions_permissions",
                    column: x => x.permission_code,
                    principalSchema: "cauvery",
                    principalTable: "permissions",
                    principalColumn: "code");
                table.ForeignKey(
                    name: "fk_role_permissions_roles",
                    column: x => x.role_id,
                    principalSchema: "cauvery",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "tenant_member_roles",
            schema: "cauvery",
            columns: table => new
            {
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_member_roles", x => new { x.tenant_id, x.user_id, x.role_id });
                table.ForeignKey(
                    name: "fk_tenant_member_roles_roles",
                    columns: x => new { x.tenant_id, x.role_id },
                    principalSchema: "cauvery",
                    principalTable: "roles",
                    principalColumns: new[] { "tenant_id", "id" });
                table.ForeignKey(
                    name: "fk_tenant_member_roles_tenant_members",
                    columns: x => new { x.tenant_id, x.user_id },
                    principalSchema: "cauvery",
                    principalTable: "tenant_members",
                    principalColumns: new[] { "tenant_id", "user_id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_email_tokens_token_hash",
            schema: "cauvery",
            table: "email_tokens",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_email_tokens_user_id",
            schema: "cauvery",
            table: "email_tokens",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_role_permissions_permission_code",
            schema: "cauvery",
            table: "role_permissions",
            column: "permission_code");

        migrationBuilder.CreateIndex(
            name: "ix_tenant_member_roles_tenant_id_role_id",
            schema: "cauvery",
            table: "tenant_member_roles",
            columns: new[] { "tenant_id", "role_id" });

        migrationBuilder.CreateIndex(
            name: "ix_tenant_members_user_id",
            schema: "cauvery",
            table: "tenant_members",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_tenants_slug",
            schema: "cauvery",
            table: "tenants",
            column: "slug",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_user_logins_user_id",
            schema: "cauvery",
            table: "user_logins",
            column: "user_id");

        // Written by hand: EF Core cannot describe an index on an expression.
        migrationBuilder.Sql("CREATE INDEX ix_users_lower_email ON cauvery.users (lower(email));");
        migrationBuilder.Sql("CREATE UNIQUE INDEX ix_user_passwords_lower_email ON cauvery.user_passwords (lower(email));");
        migrationBuilder.Sql("CREATE UNIQUE INDEX ix_roles_tenant_id_lower_name ON cauvery.roles (tenant_id, lower(name));");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "email_tokens",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "role_permissions",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "tenant_member_roles",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "user_logins",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "user_passwords",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "permissions",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "tenant_members",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "tenants",
            schema: "cauvery");

        migrationBuilder.DropTable(
            name: "users",
            schema: "cauvery");
    }
}
