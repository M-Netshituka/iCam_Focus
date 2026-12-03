// ADDED: thin fetch wrapper shared by every page. Kept dependency-free
// (no axios/jwt-decode library) since the rest of this project deliberately
// avoids extra packages where the platform already provides enough.
//
// Token storage note: the JWT is kept in sessionStorage for this basis.
// That's simple and fine for local testing/demoing, but sessionStorage is
// readable by any JS on the page, so it's vulnerable if a future change
// ever introduces an XSS bug (e.g. rendering unescaped user input). For a
// real deployment, the more secure pattern is an httpOnly cookie issued by
// the server instead - flagged here rather than silently shipped as if it
// were production-grade already.

const TAD = (() => {
  const TOKEN_KEY = "tad_token";
  const ROLE_KEY = "tad_role";
  const NAME_KEY = "tad_username";

  function saveSession(token, role, username) {
    sessionStorage.setItem(TOKEN_KEY, token);
    sessionStorage.setItem(ROLE_KEY, role);
    sessionStorage.setItem(NAME_KEY, username);
  }

  function clearSession() {
    sessionStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(ROLE_KEY);
    sessionStorage.removeItem(NAME_KEY);
  }

  function getToken() { return sessionStorage.getItem(TOKEN_KEY); }
  function getRole() { return sessionStorage.getItem(ROLE_KEY); }
  function getUsername() { return sessionStorage.getItem(NAME_KEY); }

  function isLoggedIn() { return !!getToken(); }

  // Every write endpoint in the API is guarded by [Authorize(Roles=...)];
  // this mirrors that same role list here purely so the UI can hide
  // buttons a user isn't allowed to use. The server is still the real
  // authority - hiding a button here is a UX convenience, not security;
  // the API rejects the request either way if the role doesn't match.
  function hasAnyRole(...roles) {
    const role = getRole();
    return roles.includes(role);
  }

  // Wraps fetch(): attaches the bearer token, assumes JSON in both
  // directions, and throws a readable Error on any non-2xx response so
  // callers can just try/catch instead of checking .ok everywhere.
  async function api(path, { method = "GET", body } = {}) {
    const headers = { "Content-Type": "application/json" };
    const token = getToken();
    if (token) headers["Authorization"] = "Bearer " + token;

    const response = await fetch(path, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined
    });

    if (response.status === 401) {
      clearSession();
      window.location.href = "/index.html";
      throw new Error("Session expired - please log in again.");
    }

    const contentType = response.headers.get("content-type") || "";
    const payload = contentType.includes("application/json")
      ? await response.json().catch(() => null)
      : await response.text();

    if (!response.ok) {
      const message = (payload && payload.title) || (payload && payload.message) ||
        (typeof payload === "string" && payload) || `Request failed (${response.status})`;
      throw new Error(message);
    }

    return payload;
  }

  return { saveSession, clearSession, getToken, getRole, getUsername, isLoggedIn, hasAnyRole, api };
})();
