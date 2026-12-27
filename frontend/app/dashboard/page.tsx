import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { LogoutButton } from "@/components/logout-button";
import { Profile } from "@/components/profile";
import { SessionKeeper } from "@/components/session-keeper";
import { getSession } from "@/lib/api";

export const metadata: Metadata = { title: "Your account" };

export default async function DashboardPage() {
  const session = await getSession((await cookies()).getAll());
  if (session.status === "signed-out") redirect("/login");

  return (
    <main className="mx-auto w-full max-w-2xl px-5 py-12">
      <h1 className="text-3xl font-semibold tracking-tight">Your account</h1>
      {session.status === "signed-in" ? (
        <>
          <SessionKeeper />
          <Profile user={session.user} />
          <div className="mt-8">
            <LogoutButton />
          </div>
        </>
      ) : (
        <p role="alert" className="mt-6 rounded-lg bg-alert px-4 py-3 text-alert-ink">
          Your account could not be loaded. Reload the page in a few minutes.
        </p>
      )}
    </main>
  );
}
