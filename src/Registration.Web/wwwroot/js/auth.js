const loginForm = document.getElementById("loginForm");
const loginButton = document.getElementById("loginButton");
const loginError = document.getElementById("loginError");

loginForm.addEventListener("submit", async function (event) {
  event.preventDefault();

  const username = document.getElementById("username").value.trim();

  const password = document.getElementById("password").value;

  loginError.textContent = "";
  loginButton.disabled = true;
  loginButton.textContent = "Đang đăng nhập...";

  try {
    const result = await apiRequest("/auth/login", "POST", {
      username: username,
      password: password,
    });

    if (!result.token) {
      throw new Error("Không nhận được token");
    }

    if (result.role !== "Admin" && result.role !== "Student") {
      throw new Error("Vai trò không hợp lệ");
    }

    sessionStorage.setItem("token", result.token);

    sessionStorage.setItem(
      "user",
      JSON.stringify({
        username: result.username,
        role: result.role,
        studentId: result.studentId,
      }),
    );

    if (result.role === "Admin") {
      window.location.href = "/admin.html";
    } else {
      window.location.href = "/student.html";
    }
  } catch (error) {
    loginError.textContent = error.message;
  } finally {
    loginButton.disabled = false;
    loginButton.textContent = "Đăng nhập";
  }
});
