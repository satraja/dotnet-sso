/** Loads the login page from the server, so nothing from the ended session stays in memory. */
export function leaveToLogin() {
  window.location.replace("/login");
}
