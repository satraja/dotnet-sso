import { ProviderLogo } from "@/components/provider-logo";
import { loginUrl } from "@/lib/api";
import { providers } from "@/lib/providers";

type Props = {
  /** Providers the API has set up, or null if the API cannot be reached. */
  available: string[] | null;
  failed: boolean;
};

const button = "flex min-h-12 w-full items-center gap-3 rounded-lg border border-line px-4 font-medium";

export function LoginPanel({ available, failed }: Props) {
  return (
    <main className="m-auto w-full max-w-sm px-5 py-12">
      <h1 className="text-3xl font-semibold tracking-tight">Sign in</h1>
      <p className="mt-2 text-muted">Use your Google or Microsoft account.</p>

      {available === null ? (
        <p role="alert" className="mt-6 rounded-lg bg-alert px-4 py-3 text-alert-ink">
          Sign-in is not available right now. Try again in a few minutes.
        </p>
      ) : (
        failed && (
          <p role="alert" className="mt-6 rounded-lg bg-alert px-4 py-3 text-alert-ink">
            You were not signed in. Try again, or use another account.
          </p>
        )
      )}

      <ul className="mt-6 space-y-3">
        {providers.map(({ id, name }) => (
          <li key={id}>
            {available?.includes(id) ? (
              // A plain link: this leaves the app, so Next.js must not prefetch it.
              <a href={loginUrl(id)} className={`${button} bg-surface hover:border-ink`}>
                <ProviderLogo id={id} />
                Continue with {name}
              </a>
            ) : (
              <button type="button" disabled className={`${button} cursor-not-allowed text-muted`}>
                <ProviderLogo id={id} />
                Continue with {name}
                {available && <span className="ml-auto text-sm font-normal">Not set up</span>}
              </button>
            )}
          </li>
        ))}
      </ul>
    </main>
  );
}
