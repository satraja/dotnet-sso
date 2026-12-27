# Frontend

Next.js UI for signing in with Google or Microsoft. See the [application design](../design/application/README.md).

## Requirements

- Node.js 24.15 or later
- The [backend](../backend) running on `http://localhost:5080`. Without it, the login page says that sign-in is unavailable.

## Run

```bash
npm ci
npm run dev
```

Open `http://localhost:3000`. Use `localhost`, not `127.0.0.1`, or the session cookie will not be shared with the API.

To use another API address, copy `.env.example` to `.env.local` and change it. `NEXT_PUBLIC_API_URL` is fixed at build time, so set it before `npm run build`.

## Check

```bash
npm run lint
npm test            # npm run test:watch reruns tests as you edit
npm run build
```

## Where things are

| Path | Contents |
|---|---|
| `app/` | Pages: `/login` and `/dashboard` |
| `components/` | UI, tested without a server |
| `lib/api.ts` | Every call to the API |

Pages that need a signed-in user must call `getSession` and include `<SessionKeeper />`, which keeps the session alive while the app is in use.
