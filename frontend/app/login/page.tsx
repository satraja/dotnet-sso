import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { LoginPanel } from "@/components/login-panel";
import { getProviders, getSession } from "@/lib/api";

export const metadata: Metadata = { title: "Sign in" };

export default async function LoginPage({ searchParams }: PageProps<"/login">) {
  const [{ error }, cookieStore] = await Promise.all([searchParams, cookies()]);
  const [session, available] = await Promise.all([getSession(cookieStore.getAll()), getProviders()]);
  if (session.status === "signed-in") redirect("/dashboard");

  return <LoginPanel available={available} failed={error !== undefined} />;
}
