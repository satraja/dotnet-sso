# dotnet-sso

Sign-in with Google and Microsoft: a Next.js UI, and a .NET Web API that runs the OAuth exchange, stores users in PostgreSQL and owns the session cookie.

## Read first

- `design/application/README.md`: sign-in flow, session rules and the API contract
- `design/database/README.md`: tables, rules and tenant isolation. Read it before changing the schema or adding a table.

## Layout and commands

| Folder | Run | Check |
|---|---|---|
| `backend/` (.NET 11) | `dotnet run --project src/Sso.Api` (port 5080) | `dotnet test --solution Sso.slnx` |
| `frontend/` (Next.js 16) | `npm run dev` (port 3000) | `npm run lint && npm test && npm run build` |

- Setup is in each folder's `README.md`.
- Backend tests delete and recreate the `sso_test` database. Never point them at another one.
- Local data is in the `cauvery` schema of the `postgres` database. Do not touch other databases on the server.
- After editing any `README.md`, rebuild `design/index.html`: `npm ci && npm run build` in `design/html-build`. On feature branches, leave it out and rebuild after merging, because the generated file conflicts easily.

## Workflow

- Never push to `main` and never merge a pull request. The owner reviews and merges.
- Keep backend and frontend changes on separate branches with separate pull requests.
- Update the design document in the same pull request as the change it describes.
- In each pull request, say what changed, how it was tested, what was not tested, and what is left out.
- The repository is public. Never commit secrets: use `backend/.env` for the database password and `dotnet user-secrets` for provider credentials.

## Rules that are easy to break

- Match users by provider and provider id, never by email.
- Signing in never grants access to a tenant.
- Business tables include `tenant_id`, have no foreign keys to `cauvery`, and never hard-code a schema name.
- Never edit a migration that has been applied to a shared database. Add a new one, then regenerate the SQL script.
- Indexes on expressions are hand-written SQL in the migration. Keep them if you regenerate it.
- Signed-in pages must include `<SessionKeeper />`, or active users are signed out after 8 hours.

## Status

Phase 1 is Google and Microsoft sign-in. Tables for email-and-password sign-in, tenants and roles exist, but no code uses them yet.
