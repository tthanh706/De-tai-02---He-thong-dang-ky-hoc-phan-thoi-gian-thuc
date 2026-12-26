const API_BASE_URL = "http://localhost:8086";

function getToken() {
  return sessionStorage.getItem("token");
}

function getCurrentUser() {
  return JSON.parse(sessionStorage.getItem("user") || "null");
}

function logout() {
  sessionStorage.removeItem("token");
  sessionStorage.removeItem("user");

  window.location.href = "/index.html";
}

async function apiRequest(endpoint, method = "GET", body = null) {
  const headers = {
    "Content-Type": "application/json",
  };

  const token = getToken();

  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const options = {
    method: method,
    headers: headers,
  };

  if (body !== null) {
    options.body = JSON.stringify(body);
  }

  const response = await fetch(API_BASE_URL + endpoint, options);

  const text = await response.text();

  let data = null;

  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && endpoint !== "/auth/login") {
      logout();
    }

    throw new Error(
      data?.message ||
        data?.detail ||
        (typeof data === "string" ? data : "") ||
        `Lỗi HTTP ${response.status}`,
    );
  }

  return data;
}

function requireRole(role) {
  const user = getCurrentUser();

  if (!getToken() || !user) {
    logout();
    return false;
  }

  if (user.role !== role) {
    logout();
    return false;
  }

  return true;
}
