import { expect, test, vi } from "vitest";
import { getProviders, getSession, loginUrl, renewSession, signOut } from "@/lib/api";

const user = { id: "1", email: "person@example.com", name: "Example Person", provider: "google" };
const cookies = [
  { name: "sso_session", value: "abc" },
  { name: "sso_sessionC1", value: "def" },
  { name: "other", value: "private" },
];

function stubFetch(result: Response | Error) {
  const fetch = vi.fn(async () => {
    if (result instanceof Error) throw result;
    return result;
  });
  vi.stubGlobal("fetch", fetch);
  return fetch;
}

test("loginUrl points to the API and encodes the return path", () => {
  expect(loginUrl("google", "/a?b=1")).toBe("http://api.test/auth/login/google?returnUrl=%2Fa%3Fb%3D1");
});

test("getSession passes on only the session cookie", async () => {
  const fetch = stubFetch(Response.json(user));

  expect(await getSession(cookies)).toEqual({ status: "signed-in", user });
  expect(fetch).toHaveBeenCalledWith(
    "http://api.test/auth/me",
    expect.objectContaining({ headers: { cookie: "sso_session=abc; sso_sessionC1=def" }, cache: "no-store" }),
  );
});

test("getSession does not call the API without a session cookie", async () => {
  const fetch = stubFetch(Response.json(user));

  expect(await getSession([{ name: "other", value: "x" }])).toEqual({ status: "signed-out" });
  expect(fetch).not.toHaveBeenCalled();
});

test.each([
  ["signed-out", new Response(null, { status: 401 })],
  ["unavailable", new Response(null, { status: 500 })],
  ["unavailable", new TypeError("network")],
])("getSession returns %s for %o", async (status, result) => {
  stubFetch(result);
  expect(await getSession(cookies)).toEqual({ status });
});

test("getProviders returns the list, or null when the API is unreachable", async () => {
  stubFetch(Response.json(["google"]));
  expect(await getProviders()).toEqual(["google"]);
  stubFetch(new TypeError("network"));
  expect(await getProviders()).toBeNull();
});

test("signOut sends the cookie and reports the result", async () => {
  const fetch = stubFetch(new Response(null, { status: 204 }));
  expect(await signOut()).toBe(true);
  expect(fetch).toHaveBeenCalledWith(
    "http://api.test/auth/logout",
    expect.objectContaining({ method: "POST", credentials: "include" }),
  );
  stubFetch(new TypeError("network"));
  expect(await signOut()).toBe(false);
});

test.each([
  [true, Response.json(user)],
  [false, new Response(null, { status: 401 })],
  [true, new TypeError("network")],
])("renewSession returns %s for %o", async (expected, result) => {
  stubFetch(result);
  expect(await renewSession()).toBe(expected);
});
