# Backend

.NET Web API that signs users in with Google or Microsoft. See the [application design](../design/application/README.md) and [database design](../design/database/README.md).

## Requirements

- .NET SDK 11
- PostgreSQL 18 or later on `localhost:5432`, with a `postgres` user

## Set up

Run these from `backend/`.

1. Set the database password:

   ```bash
   cp .env.example .env   # then edit DB_PASSWORD
   ```

2. Register the app with each provider you want. The API runs without them, but that provider is unavailable.

   | Provider | Where | Settings |
   |---|---|---|
   | Google | [Google Cloud Console](https://console.cloud.google.com/apis/credentials), OAuth client ID, type "Web application" | Redirect URI `http://localhost:5080/signin-google` |
   | Microsoft | [Microsoft Entra admin center](https://entra.microsoft.com), App registrations | Accounts in any organization and personal accounts; platform "Web"; redirect URI `http://localhost:5080/signin-microsoft` |

3. Store the credentials outside the repository:

   ```bash
   dotnet user-secrets set "Authentication:Google:ClientId" "<id>" --project src/Sso.Api
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<secret>" --project src/Sso.Api
   dotnet user-secrets set "Authentication:Microsoft:ClientId" "<id>" --project src/Sso.Api
   dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<secret>" --project src/Sso.Api
   ```

   For Microsoft, use the secret's **Value**, not its ID.

## Run

```bash
dotnet run --project src/Sso.Api
```

The API listens on `http://localhost:5080`. In development it creates or updates the tables in the `cauvery` schema when it starts.

## Test

```bash
dotnet test --solution Sso.slnx
```

The tests **delete and recreate** a database named `sso_test`. If your server needs a password or a different address, set `TEST_DB_CONNECTION` to a full connection string. Its database name must end in `_test`.

## Production settings

| Setting | Purpose |
|---|---|
| `ConnectionStrings__Sso`, `DB_PASSWORD` | Database |
| `Frontend__BaseUrl` | Address of the UI |
| `Authentication__Google__ClientId` and so on | Provider credentials |
| `Session__CookieDomain` | Parent domain shared by the UI and API, such as `example.com` |
| `Session__IdleHours` | Hours without activity before the session ends; 8 by default |

- Apply `src/Sso.Api/Data/Scripts/001_identity.sql` before the first start. Tables are not created automatically outside development.
- Use HTTPS; session cookies require it. Behind a reverse proxy, set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.
- With more than one server, share the [Data Protection keys](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview), or sessions work only on the server that created them.
