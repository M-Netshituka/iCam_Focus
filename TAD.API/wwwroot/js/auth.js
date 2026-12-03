// If already logged in, skip straight to the app instead of showing the
// login form again.
if (TAD.isLoggedIn()) {
  window.location.href = "/app.html";
}

document.getElementById("login-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const errorText = document.getElementById("error-text");
  errorText.textContent = "";

  const username = document.getElementById("username").value.trim();
  const password = document.getElementById("password").value;

  try {
    const result = await TAD.api("/api/account/login", {
      method: "POST",
      body: { username, password }
    });

    TAD.saveSession(result.access_token, result.role, username);
    window.location.href = "/app.html";
  } catch (err) {
    errorText.textContent = err.message;
  }
});
