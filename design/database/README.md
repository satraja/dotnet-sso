# Database design

This document describes the PostgreSQL database behind sign-in and tenants, and the rules for adding business data to it later. It is for developers working on this repository.

The entities, migration and SQL script described here arrive with the backend code in `backend/src/Sso.Api/Data`. How the API and UI use this data is in the [application design](../application/README.md).

Update it in the same pull request as any migration that changes the schema.

`index.html` is generated from this file. After editing, run `npm ci && npm run build` in `design/database/html-build`. This needs Node.js and Google Chrome; outside macOS, set `PUPPETEER_EXECUTABLE_PATH` to Chrome's location.

## Contents

1. [Scope](#1-scope)
2. [High-level diagrams](#2-high-level-diagrams)
3. [Conventions](#3-conventions)
4. [Table reference](#4-table-reference)
5. [Rules](#5-rules)
6. [Tenant isolation (not built yet)](#6-tenant-isolation-not-built-yet)
7. [Extending the design](#7-extending-the-design)
8. [Migrations](#8-migrations)
9. [Decisions and future additions](#9-decisions-and-future-additions)

## 1. Scope

| Area | Status |
|---|---|
| Users and their Google and Microsoft logins | Tables created; used by sign-in |
| Email-and-password sign-in | Tables created; no features use them yet |
| Tenants, members, roles, permissions | Tables created; no features use them yet |
| Tenant isolation levels and placement tables | Designed here only; no tables or code |
| Business data | Rules defined here; no tables yet |

Requires **PostgreSQL 18 or later**, because ids default to the built-in `uuidv7()` function.

### Local database

| Setting | Value |
|---|---|
| Server | `localhost`, port `5432` |
| Database | `postgres` |
| Schema | `cauvery` |
| User | `postgres` |
| Password | `DB_PASSWORD` in `backend/.env` |

Copy `backend/.env.example` to `backend/.env` and set the password there. Git ignores `.env`, so the password is never committed. Other environments set `DB_PASSWORD` as a real environment variable, which takes priority over the file.

## 2. High-level diagrams

### System context

```mermaid
flowchart LR
    browser["Browser"]
    ui["Next.js UI"]
    api[".NET Web API"]
    google["Google"]
    microsoft["Microsoft"]
    db[("PostgreSQL<br/>cauvery schema")]

    browser --> ui
    browser -->|"sign-in, session cookie"| api
    ui -->|"current user"| api
    api -->|"OAuth"| google
    api -->|"OAuth"| microsoft
    api --> db
```

Only the API connects to the database.

### Sign-in with Google or Microsoft

```mermaid
sequenceDiagram
    actor User
    participant UI as Next.js UI
    participant API as .NET Web API
    participant Provider as Google/Microsoft
    participant DB as PostgreSQL

    User->>UI: Open the app
    UI->>API: Is there a valid session?
    alt Session is valid
        API->>DB: Check the user is still active
        API-->>UI: Current user, no redirect
    else No session
        User->>UI: Choose a provider
        UI->>API: Go to /auth/login/{provider}
        API->>Provider: Redirect to sign in
        Provider->>API: Return with a code
        API->>Provider: Exchange the code for the profile
        API->>DB: Find the login by provider and provider_key
        alt First sign-in
            API->>DB: Insert users and user_logins
        else Returning active user
            API->>DB: Update last_login_at
        end
        API->>UI: Set session cookie and redirect
    end
```

A disabled user is refused and gets no session.

### Sign-in with a password (later phase)

```mermaid
sequenceDiagram
    actor User
    participant UI as Next.js UI
    participant API as .NET Web API
    participant DB as PostgreSQL

    User->>UI: Enter email and password
    UI->>API: Send them to the API
    API->>DB: Find user_passwords by lower(email)
    API->>API: Check lock, password and user status
    alt Correct
        API->>DB: Clear failures, save sign-in time
        API-->>UI: Set the same session cookie
    else Wrong
        API->>DB: Count failure, lock if too many
        API-->>UI: Same general error in every case
    end
```

### Entity relationships

```mermaid
erDiagram
    users ||--o{ user_logins : "signs in with"
    users ||--o| user_passwords : "may have"
    users |o--o{ email_tokens : "is sent"
    users ||--o{ tenant_members : "belongs to"
    tenants ||--o{ tenant_members : "has"
    tenants ||--o{ roles : "defines"
    tenant_members ||--o{ tenant_member_roles : "is assigned"
    roles ||--o{ tenant_member_roles : "assigned through"
    roles ||--o{ role_permissions : "grants"
    permissions ||--o{ role_permissions : "granted through"

    users {
        uuid id PK
        text email
        text display_name
        text status
    }
    user_logins {
        text provider PK
        text provider_key PK
        uuid user_id FK
    }
    user_passwords {
        uuid user_id PK, FK
        text email UK
        text password_hash
    }
    email_tokens {
        uuid id PK
        text purpose
        uuid user_id FK
        text token_hash UK
    }
    tenants {
        uuid id PK
        text slug UK
        text name
        text status
    }
    tenant_members {
        uuid tenant_id PK, FK
        uuid user_id PK, FK
    }
    roles {
        uuid id PK
        uuid tenant_id FK
        text name
        boolean is_system
    }
    permissions {
        text code PK
        text description
    }
    role_permissions {
        uuid role_id PK, FK
        text permission_code PK, FK
    }
    tenant_member_roles {
        uuid tenant_id PK, FK
        uuid user_id PK, FK
        uuid role_id PK, FK
    }
```

Timestamps and descriptions are left out here; see the [table reference](#4-table-reference).

The diagrams for tenant isolation are in [section 6](#6-tenant-isolation-not-built-yet).

## 3. Conventions

| Topic | Rule |
|---|---|
| Names | `snake_case`; plural table names. EF Core applies this automatically. |
| Constraint names | `pk_`, `fk_`, `ak_` (unique constraint), `ck_`, `ix_` (index), then the table |
| Ids | `uuid`, version 7. They sort by creation time and stay unique across databases. |
| Text | `text`, not `varchar(n)`. Limits belong in application validation. |
| Times | `timestamptz`, named `*_at`, always UTC |
| `created_at` | Set by the database default |
| `updated_at` | Default on insert, then set by `SsoDbContext` on every tracked change. Bulk updates and hand-written SQL must set it themselves. |
| Status values | Lowercase text with a check constraint, not a Postgres enum, so values are easy to add or remove |

## 4. Table reference

All tables are in the `cauvery` schema. `timestamptz` is short for `timestamp with time zone`.

### `users`

A person who can sign in.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `id` | `uuid` | `Guid` | No | `uuidv7()` | Primary key |
| `email` | `text` | `string?` | Yes | | Contact information, never used to match users |
| `display_name` | `text` | `string?` | Yes | | Name from the provider |
| `status` | `text` | `UserStatus` | No | `'active'` | `active`, `disabled` or `deleted` |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `updated_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `last_login_at` | `timestamptz` | `DateTimeOffset?` | Yes | | Last successful sign-in with any provider |
| `deleted_at` | `timestamptz` | `DateTimeOffset?` | Yes | | Set only when `status` is `deleted` |

- **Indexes:** `lower(email)`, not unique
- **Checks:** allowed `status` values; `deleted_at` is set exactly when `status` is `deleted`

### `user_logins`

A Google or Microsoft account linked to a user. A user can have several.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `provider` | `text` | `string` | No | | `google` or `microsoft` |
| `provider_key` | `text` | `string` | No | | The provider's own id for the account |
| `user_id` | `uuid` | `Guid` | No | | Owner of the login |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `last_login_at` | `timestamptz` | `DateTimeOffset?` | Yes | | Last sign-in with this login |

- **Primary key:** (`provider`, `provider_key`)
- **Foreign keys:** `user_id` to `users`, cascade on delete
- **Indexes:** `user_id`

### `user_passwords`

Lets a user sign in with an email and password. Created but not used yet. A row exists only once the email address is verified.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `user_id` | `uuid` | `Guid` | No | | Primary key, so a user has at most one password |
| `email` | `text` | `string` | No | | The sign-in name, unique ignoring case |
| `password_hash` | `text` | `string` | No | | Never the password itself |
| `password_changed_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `failed_attempts` | `integer` | `int` | No | `0` | Wrong passwords since the last success |
| `locked_until` | `timestamptz` | `DateTimeOffset?` | Yes | | Sign-in is refused until this time |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `updated_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |

- **Foreign keys:** `user_id` to `users`, cascade on delete
- **Indexes:** `lower(email)`, unique
- **Checks:** `failed_attempts` is not negative

### `email_tokens`

Single-use links sent by email. Created but not used yet.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `id` | `uuid` | `Guid` | No | `uuidv7()` | Primary key |
| `purpose` | `text` | `EmailTokenPurpose` | No | | `sign_up`, `add_password` or `password_reset` |
| `email` | `text` | `string` | No | | Where the link was sent |
| `user_id` | `uuid` | `Guid?` | Yes | | Null only for `sign_up`, because the user does not exist yet |
| `token_hash` | `text` | `string` | No | | Hash of the token in the link |
| `expires_at` | `timestamptz` | `DateTimeOffset` | No | | |
| `used_at` | `timestamptz` | `DateTimeOffset?` | Yes | | Set on first use; the link then stops working |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |

- **Foreign keys:** `user_id` to `users`, cascade on delete
- **Indexes:** `token_hash`, unique; `user_id`
- **Checks:** allowed `purpose` values; `user_id` is null exactly when `purpose` is `sign_up`

### `tenants`

A customer organization.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `id` | `uuid` | `Guid` | No | `uuidv7()` | Primary key |
| `slug` | `text` | `string` | No | | Unique URL-friendly name; can change |
| `name` | `text` | `string` | No | | Display name |
| `status` | `text` | `TenantStatus` | No | `'active'` | `active` or `suspended` |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `updated_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |

- **Indexes:** `slug`, unique. It is case-sensitive, so the application must store slugs in lowercase.
- **Checks:** allowed `status` values

### `tenant_members`

Which users belong to which tenants. A user can belong to several.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `tenant_id` | `uuid` | `Guid` | No | | |
| `user_id` | `uuid` | `Guid` | No | | |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | When the user joined |

- **Primary key:** (`tenant_id`, `user_id`)
- **Foreign keys:** `tenant_id` to `tenants` and `user_id` to `users`, both cascade on delete
- **Indexes:** `user_id`

### `roles`

A named set of permissions. Every role belongs to one tenant.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `id` | `uuid` | `Guid` | No | `uuidv7()` | Primary key |
| `tenant_id` | `uuid` | `Guid` | No | | Tenant that owns the role |
| `name` | `text` | `string` | No | | Unique within the tenant, ignoring case |
| `description` | `text` | `string?` | Yes | | |
| `is_system` | `boolean` | `bool` | No | `false` | Default role that tenants cannot edit or remove |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |
| `updated_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |

- **Unique constraint:** (`tenant_id`, `id`), the target of the foreign key from `tenant_member_roles`
- **Foreign keys:** `tenant_id` to `tenants`, cascade on delete
- **Indexes:** (`tenant_id`, `lower(name)`), unique

### `permissions`

Actions the application can check. Shared by all tenants and changed only by migrations.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `code` | `text` | `string` | No | | Primary key, for example `members.manage` |
| `description` | `text` | `string` | No | | |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | |

### `role_permissions`

The permissions each role grants.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `role_id` | `uuid` | `Guid` | No | | |
| `permission_code` | `text` | `string` | No | | |

- **Primary key:** (`role_id`, `permission_code`)
- **Foreign keys:** `role_id` to `roles`, cascade on delete; `permission_code` to `permissions`, which blocks deleting a permission in use
- **Indexes:** `permission_code`

### `tenant_member_roles`

The roles each member holds. A member can hold several.

| Column | Postgres type | .NET type | Null | Default | Description |
|---|---|---|---|---|---|
| `tenant_id` | `uuid` | `Guid` | No | | |
| `user_id` | `uuid` | `Guid` | No | | |
| `role_id` | `uuid` | `Guid` | No | | |
| `created_at` | `timestamptz` | `DateTimeOffset` | No | `now()` | When the role was assigned |

- **Primary key:** (`tenant_id`, `user_id`, `role_id`)
- **Foreign keys:** (`tenant_id`, `user_id`) to `tenant_members`, cascade on delete; (`tenant_id`, `role_id`) to `roles`, which blocks deleting a role in use
- **Indexes:** (`tenant_id`, `role_id`)

EF Core also keeps its own `__ef_migrations_history` table in this schema.

## 5. Rules

### Ways to sign in

| Method | Stored in | Status |
|---|---|---|
| Google or Microsoft | `user_logins` | Phase 1 |
| Email and password | `user_passwords` | Later phase |

Both create the same session, so everything after sign-in is identical. While the session is valid, a returning user goes straight in. After it ends, a Google or Microsoft user goes through the provider again and is matched to their existing user.

Rules for passwords, when they are built:

1. **Sign-up order:** the person enters an email, opens the emailed link, then chooses a password. The user is created only at that last step, so nobody can reserve another person's email or set a password on it.
2. **Never link accounts because the emails match.** A Google or Microsoft user can add a password only while signed in.
3. **Store hashes only.** Use ASP.NET Core `PasswordHasher` for passwords. Email tokens are random, short-lived and single-use.
4. **Lock sign-in for a while** after repeated wrong passwords.
5. **Never reveal whether an email is registered**, in sign-in, sign-up or reset responses.

### User identity

- Identify a Google or Microsoft user only by `provider` and `provider_key`, **never by email**. Email addresses from Microsoft multi-tenant sign-in may be unverified, so matching on them could let someone take over another account.
- The same person using Google and Microsoft therefore starts as two users. `user_logins` already allows several logins per user, so account linking can be added without a schema change.
- Provider access tokens are never stored.

### Removing access

| Situation | Action | When the person signs in again |
|---|---|---|
| Leaves one tenant | Delete their `tenant_members` row | Same user, without access to that tenant |
| Blocked for now | Set `status` to `disabled` | Refused until re-enabled, then everything is as before |
| Wants the account erased | Delete the user, as described below | New user, with no access to earlier tenants |

### Deleting a user

User rows are kept, so business records still point to a valid user. In one transaction:

1. Clear `email` and `display_name`.
2. Set `status` to `deleted` and set `deleted_at`.
3. Delete the user's `user_logins`, `user_passwords`, `email_tokens` and `tenant_members` rows. Role assignments are removed by cascade.

Show the old user as "Deleted user" on past records. The endpoint for this is not built yet.

If the person signs in again, they get new `users` and `user_logins` rows, because nothing remains to match them to the old ones. They do **not** get a `tenant_members` row: someone must add them to a tenant again. Otherwise a removed employee could regain access just by signing in.

### Deleting a tenant

In one transaction, delete the tenant's `tenant_members` rows first, then the `tenants` row. Its roles are removed by cascade.

Deleting only the `tenants` row fails if any member holds a role, because a role in use cannot be deleted. This also guards against accidental deletion. Once business tables exist, delete the tenant's business data before this step: it has no foreign key to `tenants`, so nothing removes it automatically.

### Roles

- The database rejects assigning a role from another tenant, because the foreign key includes `tenant_id`.
- When tenant features are built, each new tenant gets its own copies of the default roles (`owner`, `admin`, `member`) with `is_system` set. The application must enforce that flag.
- Check permissions in code, not role names, because tenants can define their own roles.

## 6. Tenant isolation (not built yet)

> Everything in this section is a design for later. The only part that applies now is the [rules for business tables](#rules-for-every-business-table), which must be followed from the first one.

### Central and tenant data

| | Central data (`cauvery`) | Tenant data (`app`, for example) |
|---|---|---|
| Answers | Who is this, which tenant are they in, and where is its data? | What are that tenant's orders, invoices and so on? |
| Contains | Users, logins, tenants, roles | Business tables |
| Used for | Every customer, at every level | Depends on the level, as below |

There is one copy of the central data, because a user can belong to several tenants. Only `cauvery` exists today.

| Level | Typical customer | Database | Schema |
|---|---|---|---|
| Shared (default) | Normal | Platform | `app` |
| Dedicated schema | Enterprise | Platform | `t_` + tenant id as 32 hex characters |
| Dedicated database | Premium | Its own, hosted by the platform or the customer | `app` |

Every request has two steps: look up the user and tenant in `cauvery`, then go to **one** of the three data locations.

```mermaid
flowchart LR
    api[".NET Web API"]

    subgraph platform["Platform: one PostgreSQL database"]
        central["Schema cauvery<br/>users, tenants, roles<br/>every customer"]
        shared["Schema app<br/>business data<br/>all normal customers"]
        enterprise["Schema t_...<br/>business data<br/>one enterprise customer"]
    end

    subgraph premium["Separate PostgreSQL database"]
        dedicated["Schema app<br/>business data<br/>one premium customer"]
    end

    api ==>|"Step 1: who and where"| central
    api -.->|"Step 2: normal"| shared
    api -.->|"Step 2: enterprise"| enterprise
    api -.->|"Step 2: premium"| dedicated
```

The separate database can be hosted by the platform or by the customer.

### Rules for every business table

1. **Use the same structure at every level.** Always include `tenant_id`, even in a dedicated database. The code stays identical and tenants can move between levels.
2. **No foreign keys to `cauvery`.** They cannot cross databases. Store `tenant_id` and `created_by` as plain `uuid` values, checked by the application.
3. **Include `tenant_id` in foreign keys between business tables**, so a row cannot refer to another tenant's data.
4. **Put all business tables in one schema**, with the business area as a prefix, such as `sales_orders`. Never write the schema name in code or migrations.
5. **Generate ids in the application** with `Guid.CreateVersion7()`. A customer's database may be older than PostgreSQL 18.
6. **Store user ids only**, never copies of names or emails. Deleting a user then only affects central data.
7. **No joins or transactions across central and tenant data.** If both must change, use an [outbox](https://microservices.io/patterns/data/transactional-outbox.html).

### Placement tables

These record where each tenant's data lives. A tenant without a placement row uses the shared level, so adding these tables needs no change to existing ones.

**`cauvery.data_stores`**: databases that can hold tenant data.

| Column | Postgres type | Null | Description |
|---|---|---|---|
| `id` | `uuid` | No | Primary key |
| `name` | `text` | No | Unique |
| `hosting` | `text` | No | `platform` or `customer` |
| `secret_ref` | `text` | No | Name of the connection string in the secret store. **Never the connection string itself.** |
| `status` | `text` | No | `active` or `disabled` |
| `created_at`, `updated_at` | `timestamptz` | No | |

**`cauvery.tenant_placements`**: at most one row per tenant.

| Column | Postgres type | Null | Description |
|---|---|---|---|
| `tenant_id` | `uuid` | No | Primary key; foreign key to `tenants` |
| `isolation` | `text` | No | `shared`, `schema` or `database` |
| `data_store_id` | `uuid` | No | Foreign key to `data_stores` |
| `schema_name` | `text` | No | Built from the tenant id, never from the slug |
| `status` | `text` | No | `provisioning`, `active` or `moving` |
| `migration_version` | `text` | Yes | Last migration applied to this location |
| `created_at`, `updated_at` | `timestamptz` | No | |

(`data_store_id`, `schema_name`) is unique where `isolation` is not `shared`.

### Finding a tenant's data

```mermaid
sequenceDiagram
    participant Client
    participant API as .NET Web API
    participant Central as cauvery schema
    participant Secrets as Secret store
    participant Data as Tenant data

    Client->>API: Request for a tenant
    API->>Central: Is the user a member? Where is the data?
    Central-->>API: Membership and placement
    alt Not a member
        API-->>Client: 403 Forbidden
    else Member
        API->>Secrets: Read the connection string (cached)
        API->>Data: Connect with the tenant's schema and run the query
        Data-->>API: Rows
        API-->>Client: Response
    end
```

- `SsoDbContext` stays for central data only. Business modules use a separate `TenantDbContext` with its own migrations.
- One resolver turns the current tenant into a database and schema. Business code never knows the level.
- The schema is set through the connection's search path, with one connection pool per location. EF Core then needs no separate model per schema.
- At the shared level, an EF Core filter on `tenant_id` applies to every query. Postgres row-level security is recommended as a second safeguard.

### Operating several locations

- **Migrations:** a runner updates every location and records its version. Some may be behind or offline, so each schema change must also work with the previous version of the application.
- **Moving a tenant:** set the placement to `moving`, which pauses writes. Copy the rows by `tenant_id`, compare counts, switch the placement, then remove the old rows.
- **Customer-hosted databases:** these need private networking and an agreement on who handles backups and upgrades. An outage in one must not affect other tenants.
- **Customers who need sign-in data isolated too:** give them a separate deployment of the whole application.

## 7. Extending the design

### Adding business tables

Example of a sales module that follows the rules above:

```sql
CREATE TABLE sales_orders (
    id          uuid PRIMARY KEY,          -- generated by the application
    tenant_id   uuid NOT NULL,             -- no foreign key: cauvery may be in another database
    created_by  uuid NOT NULL,             -- users.id, also without a foreign key
    status      text NOT NULL,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now(),
    UNIQUE (tenant_id, id)
);

CREATE TABLE sales_order_lines (
    id          uuid PRIMARY KEY,
    tenant_id   uuid NOT NULL,
    order_id    uuid NOT NULL,
    quantity    integer NOT NULL CHECK (quantity > 0),
    FOREIGN KEY (tenant_id, order_id) REFERENCES sales_orders (tenant_id, id) ON DELETE CASCADE
);
CREATE INDEX ix_sales_order_lines_tenant_id_order_id ON sales_order_lines (tenant_id, order_id);
```

### Adding a sign-in provider

No schema change. Register the provider in the API and give it a new, permanent `provider` value, such as `github`.

### Adding a permission

Add a migration that inserts the row into `permissions`, then check that code in the API. Grant it to existing default roles in the same migration if they need it.

## 8. Migrations

The EF Core entities are the source of truth. Run these commands from `backend/`:

```bash
dotnet tool restore

# 1. Create a migration after changing the entities
dotnet ef migrations add <Name> --project src/Sso.Api -o Data/Migrations

# 2. Export the full SQL script for review
dotnet ef migrations script --idempotent --project src/Sso.Api -o src/Sso.Api/Data/Scripts/001_identity.sql

# 3. Apply it to the database in appsettings.Development.json
dotnet ef database update --project src/Sso.Api
```

- The script is idempotent: it skips migrations that were already applied. Regenerate it; never edit it by hand.
- Outside development, apply the reviewed script instead of running `database update`.
- Indexes on expressions, such as `lower(email)`, are written as SQL inside the migration because EF Core cannot describe them.
- Never edit a migration that has been applied to a shared database. Add a new one.

## 9. Decisions and future additions

| Decision | Reason |
|---|---|
| Users have no `tenant_id` | One person can belong to several tenants, with different roles in each |
| Tenant tables created before tenant features | Business tables can include `tenant_id` from the start, avoiding a later backfill |
| Passwords in their own table | Most users have none, and `users` stays free of secrets |
| Password tables created before the feature | They need no change to existing tables, and the full sign-in model can be reviewed together |
| Roles belong to a tenant, with no shared global roles | The database can then guarantee that a role and its member share a tenant |
| Deleted users are anonymized, not removed | Business history stays valid without keeping personal data |
| `tenant_id` kept in dedicated databases | One codebase for every level, and tenants can move |
| Business tables have no foreign keys to `cauvery` | Tenant data can live in another database. The cost is that the application must check these ids. |

Possible additions, none of which change existing tables:

- **Sign-in history:** a `sign_in_events` table. It would hold personal data such as IP addresses, so it needs a retention period.
- **Account linking:** let a signed-in user add a second provider.
- **Undo period for deletion:** wait, for example, 30 days before clearing a user's details.
- **Invitations:** a `tenant_invitations` table.
- **Placement tables and row-level security:** see [section 6](#6-tenant-isolation-not-built-yet).
