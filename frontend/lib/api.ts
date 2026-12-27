// The contract is described in design/application/README.md.

export const apiUrl = (process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5080").replace(/\/$/, "");

const sessionCookie = "sso_session";

export type CurrentUser = {
  id: string;
  email: string | null;
  name: string | null;
  provider: string;
};

export type Session =
  | { status: "signed-in"; user: CurrentUser }
  | { status: "signed-out" }
  | { status: "unavailable" };

export function loginUrl(provider: string, returnUrl = "/dashboard") {
  return `${apiUrl}/auth/login/${provider}?returnUrl=${encodeURIComponent(returnUrl)}`;
}

/** Reads the session on the server, passing on the browser's session cookie. */
export async function getSession(cookies: { name: string; value: string }[]): Promise<Session> {
  // The API splits a large cookie into sso_session, sso_sessionC1 and so on.
  const cookie = cookies
    .filter(({ name }) => name.startsWith(sessionCookie))
    .map(({ name, value }) => `${name}=${value}`)
    .join("; ");
  if (!cookie) return { status: "signed-out" };

  const response = await request("/auth/me", { headers: { cookie } });
  if (response?.status === 401) return { status: "signed-out" };
  if (!response?.ok) return { status: "unavailable" };
  return { status: "signed-in", user: await response.json() };
}

/** Lists the providers that are set up, or returns null if the API cannot be reached. */
export async function getProviders(): Promise<string[] | null> {
  const response = await request("/auth/providers");
  return response?.ok ? response.json() : null;
}

/** Called from the browser. Returns false if signing out failed. */
export async function signOut(): Promise<boolean> {
  const response = await request("/auth/logout", { method: "POST", credentials: "include" });
  return response?.ok ?? false;
}

/**
 * Called from the browser, because only then can the API's renewed cookie reach it.
 * Returns false once the session has ended, but not when the API is merely unreachable.
 */
export async function renewSession(): Promise<boolean> {
  const response = await request("/auth/me", { credentials: "include" });
  return response?.status !== 401;
}

async function request(path: string, init?: RequestInit): Promise<Response | null> {
  try {
    return await fetch(apiUrl + path, { cache: "no-store", signal: AbortSignal.timeout(10_000), ...init });
  } catch {
    return null;
  }
}
