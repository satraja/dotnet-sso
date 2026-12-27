"use client";

import { useEffect } from "react";
import { renewSession } from "@/lib/api";
import { leaveToLogin } from "@/lib/navigation";

/**
 * Renews the session when a signed-in page opens or is returned to, and leaves once it has ended.
 * Pages rendered on the server cannot do this, because the renewed cookie would not reach the browser.
 */
export function SessionKeeper() {
  useEffect(() => {
    async function renew() {
      if (document.visibilityState === "visible" && !(await renewSession())) leaveToLogin();
    }
    renew();
    document.addEventListener("visibilitychange", renew);
    return () => document.removeEventListener("visibilitychange", renew);
  }, []);
  return null;
}
