import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, test, vi } from "vitest";
import { LoginPanel } from "@/components/login-panel";
import { LogoutButton } from "@/components/logout-button";
import { Profile } from "@/components/profile";
import { SessionKeeper } from "@/components/session-keeper";
import { renewSession, signOut } from "@/lib/api";
import { leaveToLogin } from "@/lib/navigation";

vi.mock("@/lib/navigation", () => ({ leaveToLogin: vi.fn() }));
vi.mock("@/lib/api", async (original) => ({
  ...(await original<typeof import("@/lib/api")>()),
  signOut: vi.fn(),
  renewSession: vi.fn(),
}));

beforeEach(() => {
  vi.mocked(leaveToLogin).mockReset();
  vi.mocked(signOut).mockReset();
  vi.mocked(renewSession).mockReset();
});

describe("LoginPanel", () => {
  test("links each available provider to the API", () => {
    render(<LoginPanel available={["google", "microsoft"]} failed={false} />);

    for (const [name, id] of [["Google", "google"], ["Microsoft", "microsoft"]])
      expect(screen.getByRole("link", { name: `Continue with ${name}` })).toHaveAttribute(
        "href",
        `http://api.test/auth/login/${id}?returnUrl=%2Fdashboard`,
      );
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  test("disables a provider that is not set up", () => {
    render(<LoginPanel available={["google"]} failed={false} />);

    expect(screen.getByRole("button", { name: /Microsoft.*Not set up/ })).toBeDisabled();
    expect(screen.getByRole("link", { name: /Google/ })).toBeInTheDocument();
  });

  test("explains a failed sign-in", () => {
    render(<LoginPanel available={["google"]} failed />);
    expect(screen.getByRole("alert")).toHaveTextContent("You were not signed in");
  });

  test("explains that the API cannot be reached", () => {
    render(<LoginPanel available={null} failed />);
    expect(screen.getByRole("alert")).toHaveTextContent("Sign-in is not available right now");
    expect(screen.queryByRole("link")).not.toBeInTheDocument();
  });
});

describe("Profile", () => {
  test("shows the user, and says when a detail is missing", () => {
    render(<Profile user={{ id: "1", name: null, email: "person@example.com", provider: "microsoft" }} />);

    expect(screen.getByText("person@example.com")).toBeInTheDocument();
    expect(screen.getByText("Microsoft")).toBeInTheDocument();
    expect(screen.getByText("Not provided")).toBeInTheDocument();
  });
});

describe("LogoutButton", () => {
  test("signs out, then goes to the login page", async () => {
    vi.mocked(signOut).mockResolvedValue(true);
    render(<LogoutButton />);

    await userEvent.click(screen.getByRole("button", { name: "Sign out" }));

    expect(leaveToLogin).toHaveBeenCalledOnce();
  });

  test("stays on the page and shows an error if signing out fails", async () => {
    vi.mocked(signOut).mockResolvedValue(false);
    render(<LogoutButton />);

    await userEvent.click(screen.getByRole("button", { name: "Sign out" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("You are still signed in");
    expect(screen.getByRole("button", { name: "Sign out" })).toBeEnabled();
    expect(leaveToLogin).not.toHaveBeenCalled();
  });
});

describe("SessionKeeper", () => {
  test("renews the session on opening and on returning to the page", async () => {
    vi.mocked(renewSession).mockResolvedValue(true);
    render(<SessionKeeper />);
    expect(renewSession).toHaveBeenCalledTimes(1);

    fireEvent(document, new Event("visibilitychange"));

    expect(renewSession).toHaveBeenCalledTimes(2);
    expect(leaveToLogin).not.toHaveBeenCalled();
  });

  test("goes to the login page once the session has ended", async () => {
    vi.mocked(renewSession).mockResolvedValue(false);
    render(<SessionKeeper />);
    await waitFor(() => expect(leaveToLogin).toHaveBeenCalledOnce());
  });
});
