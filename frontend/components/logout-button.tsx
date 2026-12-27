"use client";

import { useState } from "react";
import { signOut } from "@/lib/api";
import { leaveToLogin } from "@/lib/navigation";

export function LogoutButton() {
  const [state, setState] = useState<"idle" | "busy" | "failed">("idle");

  async function handleClick() {
    setState("busy");
    if (await signOut()) leaveToLogin();
    else setState("failed");
  }

  return (
    <div>
      <button
        type="button"
        onClick={handleClick}
        disabled={state === "busy"}
        className="min-h-11 rounded-lg border border-line bg-surface px-4 font-medium hover:border-ink disabled:cursor-wait disabled:text-muted"
      >
        {state === "busy" ? "Signing out…" : "Sign out"}
      </button>
      {state === "failed" && (
        <p role="alert" className="mt-3 text-alert-ink">
          You are still signed in. Check your connection and try again.
        </p>
      )}
    </div>
  );
}
