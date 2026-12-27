# Application design: sign-in

This document describes how the Next.js UI and the .NET API work together to sign users in. It is the contract between the backend and frontend branches, so change it in the same pull request as any change to the endpoints.

The data behind it is in the [database design](../database/README.md).

## Phases

| Phase | Scope |
|---|---|
| 1 | Sign in with Google or Microsoft, see your profile, sign out |
| Later | Email-and-password users, tenants and roles |

## Who does what

| Part | Local address | Responsibility |
|---|---|---|
| Next.js UI | `http://localhost:3000` | Pages only. Never sees provider tokens or client secrets. |
| .NET API | `http://localhost:5080` | Talks to Google and Microsoft, stores users, owns the session |

```mermaid
flowchart TB
    browser["Browser"]
    subgraph app["This application"]
        ui["Next.js UI<br/>localhost:3000"]
        api[".NET API<br/>localhost:5080"]
    end
    db[("PostgreSQL")]
    providers["Google/Microsoft"]

    browser -->|"pages"| ui
    browser -->|"sign-in, sign-out, session"| api
    ui -->|"who is signed in?"| api
    api --> db
    api <-->|"OAuth"| providers
```

## Sign-in flow

```mermaid
sequenceDiagram
    actor User
    participant UI as Next.js UI
    participant API as .NET Web API
    participant Provider as Google/Microsoft

    User->>UI: Choose Google or Microsoft
    UI->>API: GET /auth/login/google?returnUrl=/dashboard
    API->>Provider: Redirect to sign in
    Provider->>API: Return to /signin-google with a code
    API->>Provider: Exchange the code for the profile
    API->>API: Create or update the user
    API->>UI: Set the cookie and redirect to /dashboard
    UI->>API: GET /auth/me with the cookie
    API-->>UI: Current user
```

If the user cancels or sign-in fails, the API redirects to `/login?error=signin_failed`.

## API contract

| Endpoint | Success | Failure |
|---|---|---|
| `GET /auth/providers` | `200` with the providers that are set up | |
| `GET /auth/login/{provider}?returnUrl=` | Redirect to the provider | `404` if the provider is unknown or not set up |
| `GET /auth/me` | `200` with the current user | `401` if not signed in |
| `POST /auth/logout` | `204`, cookie cleared | |

`{provider}` is `google` or `microsoft`. `returnUrl` is a path in the UI, such as `/dashboard`; anything else is replaced with `/dashboard`.

`GET /auth/providers`:

```json
["google", "microsoft"]
```

`GET /auth/me`. `email` and `name` can be `null`:

```json
{
  "id": "0198c0de-0000-7000-8000-000000000001",
  "email": "person@example.com",
  "name": "Example Person",
  "provider": "google"
}
```

## Session

- The API sets a cookie named `sso_session`. It is `HttpOnly`, so browser scripts cannot read it, `SameSite=Lax`, and `Secure` outside development.
- It ends when the browser closes. Some browsers restore cookies when reopened, so it also expires after 8 hours without activity. This is a setting.
- Activity counts only when the browser itself calls the API, because the UI's server cannot pass a renewed cookie back. Signed-in pages therefore call `/auth/me` from the browser when they are opened or returned to.
- While it is valid, users are not sent to Google or Microsoft again.
- The API checks on each request that the user is still active, so disabling or deleting a user ends their session.
- Signing out ends the session in this app only, not at Google or Microsoft.

```mermaid
stateDiagram-v2
    state "Signed out" as out
    state "Signed in" as active
    [*] --> out
    out --> active: Google or Microsoft confirms the user
    active --> active: Activity renews the 8 hours
    active --> out: Sign out, or close the browser
    active --> out: 8 hours without activity
    active --> out: User is disabled or deleted
```

## Security rules

- Users are matched by the provider's user id, never by email.
- `returnUrl` accepts local paths only, so sign-in links cannot send people to another site.
- Only the configured UI address may call the API from a browser.
- Client secrets stay in the API's configuration, outside the repository.

## UI pages

| Page | Behaviour |
|---|---|
| `/` | Goes to `/dashboard` |
| `/login` | Google and Microsoft buttons. A provider that is not set up is shown as unavailable. Goes to `/dashboard` if already signed in. |
| `/dashboard` | Profile and sign-out button. Goes to `/login` if not signed in. |

## Production

Use HTTPS, and host the UI and API under one parent domain, such as `app.example.com` and `api.example.com`. The cookie's domain must then be set to the parent domain so that the UI's server can receive it.
