DO $EFHistory$
BEGIN
    IF pg_catalog.to_regclass('cauvery.__ef_migrations_history') IS NULL THEN
        BEGIN
            DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'cauvery') THEN
        CREATE SCHEMA cauvery;
    END IF;
END $EF$;
        EXCEPTION WHEN duplicate_schema OR duplicate_table OR duplicate_object OR unique_violation THEN
            NULL;
        END;
        PERFORM 1 FROM pg_catalog.pg_class LIMIT 1;
        BEGIN
            CREATE TABLE IF NOT EXISTS cauvery.__ef_migrations_history (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___ef_migrations_history" PRIMARY KEY ("MigrationId")
);
        EXCEPTION WHEN duplicate_schema OR duplicate_table OR duplicate_object OR unique_violation THEN
            NULL;
        END;
        PERFORM 1 FROM pg_catalog.pg_class LIMIT 1;
    END IF;
END $EFHistory$;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'cauvery') THEN
            CREATE SCHEMA cauvery;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.permissions (
        code text NOT NULL,
        description text NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_permissions PRIMARY KEY (code)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.tenants (
        id uuid NOT NULL DEFAULT (uuidv7()),
        slug text NOT NULL,
        name text NOT NULL,
        status text NOT NULL DEFAULT 'active',
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_tenants PRIMARY KEY (id),
        CONSTRAINT ck_tenants_status CHECK (status IN ('active', 'suspended'))
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.users (
        id uuid NOT NULL DEFAULT (uuidv7()),
        email text,
        display_name text,
        status text NOT NULL DEFAULT 'active',
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        last_login_at timestamp with time zone,
        deleted_at timestamp with time zone,
        CONSTRAINT pk_users PRIMARY KEY (id),
        CONSTRAINT ck_users_deleted_at CHECK ((status = 'deleted') = (deleted_at IS NOT NULL)),
        CONSTRAINT ck_users_status CHECK (status IN ('active', 'disabled', 'deleted'))
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.roles (
        id uuid NOT NULL DEFAULT (uuidv7()),
        tenant_id uuid NOT NULL,
        name text NOT NULL,
        description text,
        is_system boolean NOT NULL DEFAULT FALSE,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_roles PRIMARY KEY (id),
        CONSTRAINT ak_roles_tenant_id_id UNIQUE (tenant_id, id),
        CONSTRAINT fk_roles_tenants FOREIGN KEY (tenant_id) REFERENCES cauvery.tenants (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.email_tokens (
        id uuid NOT NULL DEFAULT (uuidv7()),
        purpose text NOT NULL,
        email text NOT NULL,
        user_id uuid,
        token_hash text NOT NULL,
        expires_at timestamp with time zone NOT NULL,
        used_at timestamp with time zone,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_email_tokens PRIMARY KEY (id),
        CONSTRAINT ck_email_tokens_purpose CHECK (purpose IN ('sign_up', 'add_password', 'password_reset')),
        CONSTRAINT ck_email_tokens_user_id CHECK ((purpose = 'sign_up') = (user_id IS NULL)),
        CONSTRAINT fk_email_tokens_users FOREIGN KEY (user_id) REFERENCES cauvery.users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.tenant_members (
        tenant_id uuid NOT NULL,
        user_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_tenant_members PRIMARY KEY (tenant_id, user_id),
        CONSTRAINT fk_tenant_members_tenants FOREIGN KEY (tenant_id) REFERENCES cauvery.tenants (id) ON DELETE CASCADE,
        CONSTRAINT fk_tenant_members_users FOREIGN KEY (user_id) REFERENCES cauvery.users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.user_logins (
        provider text NOT NULL,
        provider_key text NOT NULL,
        user_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        last_login_at timestamp with time zone,
        CONSTRAINT pk_user_logins PRIMARY KEY (provider, provider_key),
        CONSTRAINT fk_user_logins_users FOREIGN KEY (user_id) REFERENCES cauvery.users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.user_passwords (
        user_id uuid NOT NULL,
        email text NOT NULL,
        password_hash text NOT NULL,
        password_changed_at timestamp with time zone NOT NULL DEFAULT (now()),
        failed_attempts integer NOT NULL DEFAULT 0,
        locked_until timestamp with time zone,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_user_passwords PRIMARY KEY (user_id),
        CONSTRAINT ck_user_passwords_failed_attempts CHECK (failed_attempts >= 0),
        CONSTRAINT fk_user_passwords_users FOREIGN KEY (user_id) REFERENCES cauvery.users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.role_permissions (
        role_id uuid NOT NULL,
        permission_code text NOT NULL,
        CONSTRAINT pk_role_permissions PRIMARY KEY (role_id, permission_code),
        CONSTRAINT fk_role_permissions_permissions FOREIGN KEY (permission_code) REFERENCES cauvery.permissions (code),
        CONSTRAINT fk_role_permissions_roles FOREIGN KEY (role_id) REFERENCES cauvery.roles (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE TABLE cauvery.tenant_member_roles (
        tenant_id uuid NOT NULL,
        user_id uuid NOT NULL,
        role_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT pk_tenant_member_roles PRIMARY KEY (tenant_id, user_id, role_id),
        CONSTRAINT fk_tenant_member_roles_roles FOREIGN KEY (tenant_id, role_id) REFERENCES cauvery.roles (tenant_id, id),
        CONSTRAINT fk_tenant_member_roles_tenant_members FOREIGN KEY (tenant_id, user_id) REFERENCES cauvery.tenant_members (tenant_id, user_id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE UNIQUE INDEX ix_email_tokens_token_hash ON cauvery.email_tokens (token_hash);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_email_tokens_user_id ON cauvery.email_tokens (user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_role_permissions_permission_code ON cauvery.role_permissions (permission_code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_tenant_member_roles_tenant_id_role_id ON cauvery.tenant_member_roles (tenant_id, role_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_tenant_members_user_id ON cauvery.tenant_members (user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE UNIQUE INDEX ix_tenants_slug ON cauvery.tenants (slug);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_user_logins_user_id ON cauvery.user_logins (user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE INDEX ix_users_lower_email ON cauvery.users (lower(email));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE UNIQUE INDEX ix_user_passwords_lower_email ON cauvery.user_passwords (lower(email));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    CREATE UNIQUE INDEX ix_roles_tenant_id_lower_name ON cauvery.roles (tenant_id, lower(name));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM cauvery.__ef_migrations_history WHERE "MigrationId" = '20261227142816_InitialIdentity') THEN
    INSERT INTO cauvery.__ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20261227142816_InitialIdentity', '11.0.1');
    END IF;
END $EF$;
COMMIT;

