// =====================================
// KHOI TAO TRANG SINH VIEN
// =====================================

document.addEventListener("DOMContentLoaded", async () => {
  if (!requireRole("Student")) {
    return;
  }

  const user = getCurrentUser();

  try {
    const profile = await apiRequest("/auth/me");

    document.getElementById("studentUsername").textContent =
      profile.fullName || user.username;

    document.getElementById("studentWelcome").textContent =
      `Xin chào, ${profile.fullName || user.username}!`;
  } catch (error) {
    document.getElementById("studentUsername").textContent = user.username;

    document.getElementById("studentWelcome").textContent =
      `Xin chào, ${user.username}!`;

    console.error(error);
  }

  await loadStudentOverview();
});

// =====================================
// CHUYEN TRANG SINH VIEN
// =====================================

function showStudentPage(page, button) {
  document.querySelectorAll(".student-page").forEach((section) => {
    section.hidden = true;
  });

  document.querySelectorAll(".student-nav-item").forEach((item) => {
    item.classList.remove("active");
  });

  document.getElementById("student-page-" + page).hidden = false;

  if (button) {
    button.classList.add("active");
  }

  if (page === "overview") {
    loadStudentOverview();
  }
  if (page === "courses") {
    loadStudentCourses();
  }
  if (page === "registrations") {
    loadStudentRegistrations();
  }
  if (page === "profile") {
    loadStudentProfile();
  }
}

// =====================================
// THONG KE SINH VIEN
// =====================================

async function loadStudentOverview() {
  const errorElement = document.getElementById("studentOverviewError");

  errorElement.textContent = "";

  try {
    const profile = await apiRequest("/auth/me");

    const [courseResponse, registrationResponse] = await Promise.all([
      apiRequest("/courses"),

      apiRequest(`/students/${profile.studentId}/registrations`),
    ]);

    const courses = Array.isArray(courseResponse)
      ? courseResponse
      : courseResponse.value;

    const registrations = Array.isArray(registrationResponse)
      ? registrationResponse
      : registrationResponse.value;

    // Loc hoc phan dang dang ky

    const activeRegistrations = registrations.filter(
      (item) => item.status === "Registered",
    );

    // Dem so hoc phan da dang ky

    const totalRegistered = activeRegistrations.length;

    // Tinh tong so tin chi

    const totalCredits = activeRegistrations.reduce(
      (total, item) => total + item.credits,
      0,
    );

    // Lay danh sach ID hoc phan da dang ky

    const registeredCourseIds = new Set(
      activeRegistrations.map((item) => item.courseId),
    );

    // Dem hoc phan con co the dang ky

    const availableCourses = courses.filter(
      (course) =>
        course.remainingSeats > 0 && !registeredCourseIds.has(course.id),
    ).length;

    // Hien thi ket qua len giao dien

    document.getElementById("studentTotalRegistered").textContent =
      totalRegistered;

    document.getElementById("studentTotalCredits").textContent = totalCredits;

    document.getElementById("studentAvailableCourses").textContent =
      availableCourses;
  } catch (error) {
    errorElement.textContent =
      "Không thể tải dữ liệu thống kê: " + error.message;

    console.error(error);
  }
}

// =====================================
// TRA CUU HOC PHAN
// =====================================

let studentCourses = [];

let studentRegisteredCourseIds = new Set();

async function loadStudentCourses() {
  const errorElement = document.getElementById("studentCourseError");

  errorElement.textContent = "";

  try {
    const profile = await apiRequest("/auth/me");

    const [courseResponse, registrationResponse] = await Promise.all([
      apiRequest("/courses"),

      apiRequest(`/students/${profile.studentId}/registrations`),
    ]);

    studentCourses = Array.isArray(courseResponse)
      ? courseResponse
      : courseResponse.value;

    const registrations = Array.isArray(registrationResponse)
      ? registrationResponse
      : registrationResponse.value;

    studentRegisteredCourseIds = new Set(
      registrations
        .filter((item) => item.status === "Registered")
        .map((item) => item.courseId),
    );

    filterStudentCourses();
  } catch (error) {
    errorElement.textContent = error.message;
  }
}

// =====================================
// TIM KIEM VA LOC HOC PHAN
// =====================================

function filterStudentCourses() {
  const keyword = document
    .getElementById("studentCourseSearch")
    .value.trim()
    .toLowerCase();

  const status = document.getElementById("studentCourseStatus").value;

  const filtered = studentCourses.filter((course) => {
    const searchText = [course.courseCode, course.courseName, course.lecturer]
      .join(" ")
      .toLowerCase();

    const registered = studentRegisteredCourseIds.has(course.id);

    const available = course.remainingSeats > 0 && !registered;

    const full = course.remainingSeats <= 0 && !registered;

    const matchKeyword = searchText.includes(keyword);

    const matchStatus =
      status === "" ||
      (status === "available" && available) ||
      (status === "full" && full) ||
      (status === "registered" && registered);

    return matchKeyword && matchStatus;
  });

  document.getElementById("studentCourseResultCount").textContent =
    `Hiển thị ${filtered.length}/${studentCourses.length} học phần`;

  renderStudentCourses(filtered);
}

// =====================================
// HIEN THI DANH SACH HOC PHAN
// =====================================

function renderStudentCourses(courses) {
  const container = document.getElementById("studentCourseList");

  container.replaceChildren();

  if (courses.length === 0) {
    const message = document.createElement("p");

    message.textContent = "Không tìm thấy học phần phù hợp.";

    container.appendChild(message);

    return;
  }

  courses.forEach((course) => {
    const registered = studentRegisteredCourseIds.has(course.id);

    const full = course.remainingSeats <= 0;

    const percent =
      course.capacity > 0
        ? Math.min(100, (course.registeredCount / course.capacity) * 100)
        : 0;

    const card = document.createElement("div");

    card.className = "student-course-card";

    card.innerHTML = `
            <span class="student-course-code"></span>

            <h3></h3>

            <div class="student-course-info">

                <p class="course-lecturer"></p>

                <p class="course-credits"></p>

                <p class="course-capacity"></p>

                <p class="course-registered"></p>

                <p class="course-remaining"></p>

                <div class="student-seat-bar">
                    <div class="student-seat-fill"></div>
                </div>

            </div>

            <button class="student-course-button"></button>
        `;

    card.querySelector(".student-course-code").textContent = course.courseCode;

    card.querySelector("h3").textContent = course.courseName;

    card.querySelector(".course-lecturer").textContent =
      "Giảng viên: " + course.lecturer;

    card.querySelector(".course-credits").textContent =
      "Số tín chỉ: " + course.credits;

    card.querySelector(".course-capacity").textContent =
      "Sức chứa: " + course.capacity;

    card.querySelector(".course-registered").textContent =
      "Đã đăng ký: " + course.registeredCount;

    card.querySelector(".course-remaining").textContent =
      "Còn lại: " + course.remainingSeats + " chỗ";

    card.querySelector(".student-seat-fill").style.width = percent + "%";

    const button = card.querySelector(".student-course-button");

    if (registered) {
      button.textContent = "Đã đăng ký";

      button.classList.add("registered");

      button.disabled = true;
    } else if (full) {
      button.textContent = "Hết chỗ";

      button.classList.add("full");

      button.disabled = true;
    } else {
      button.textContent = "Đăng ký học phần";

      button.onclick = () => {
        openStudentRegisterForm(course);
      };
    }

    container.appendChild(card);
  });
}

// =====================================
// DAT LAI BO LOC
// =====================================

function resetStudentCourseFilter() {
  document.getElementById("studentCourseSearch").value = "";

  document.getElementById("studentCourseStatus").value = "";

  filterStudentCourses();
}

// =====================================
// DANG KY HOC PHAN
// =====================================

let selectedRegisterCourse = null;

let isRegistering = false;

let studentToastTimer = null;

// MO POPUP

function openStudentRegisterForm(course) {
  if (isRegistering) {
    return;
  }

  selectedRegisterCourse = course;

  document.getElementById("registerCourseCode").textContent = course.courseCode;

  document.getElementById("registerCourseName").textContent = course.courseName;

  document.getElementById("registerCourseLecturer").textContent =
    "Giảng viên: " + course.lecturer;

  document.getElementById("registerCourseCredits").textContent =
    "Số tín chỉ: " + course.credits;

  document.getElementById("registerCourseSeats").textContent =
    "Số chỗ còn lại: " + course.remainingSeats;

  document.getElementById("studentRegisterError").textContent = "";

  document.getElementById("studentRegisterModal").hidden = false;
}

// DONG POPUP

function closeStudentRegisterForm() {
  if (isRegistering) {
    return;
  }

  document.getElementById("studentRegisterModal").hidden = true;

  selectedRegisterCourse = null;
}

// XAC NHAN DANG KY

async function confirmStudentRegistration() {
  if (!selectedRegisterCourse || isRegistering) {
    return;
  }

  const button = document.getElementById("confirmRegisterButton");

  const errorElement = document.getElementById("studentRegisterError");

  const course = selectedRegisterCourse;

  isRegistering = true;

  button.disabled = true;

  button.textContent = "Đang xử lý...";

  errorElement.textContent = "";

  try {
    const profile = await apiRequest("/auth/me");

    await apiRequest(
      "/registrations",

      "POST",

      {
        studentId: profile.studentId,
        courseId: course.id,
      },
    );

    isRegistering = false;

    closeStudentRegisterForm();

    showStudentToast("Đăng ký thành công: " + course.courseName);

    await Promise.all([loadStudentCourses(), loadStudentOverview()]);
  } catch (error) {
    errorElement.textContent = error.message;

    await loadStudentCourses();
  } finally {
    isRegistering = false;

    button.disabled = false;

    button.textContent = "Xác nhận đăng ký";
  }
}

// THONG BAO KET QUA

function showStudentToast(message, isError = false) {
  const toast = document.getElementById("studentToast");

  clearTimeout(studentToastTimer);

  toast.textContent = message;

  toast.classList.toggle("error", isError);

  toast.hidden = false;

  studentToastTimer = setTimeout(() => {
    toast.hidden = true;
  }, 4000);
}

// DONG POPUP KHI NHAN ESC

document.addEventListener("keydown", (event) => {
  if (event.key === "Escape") {
    closeStudentRegisterForm();
  }
});

// DONG POPUP KHI BAM RA NGOAI

document
  .getElementById("studentRegisterModal")
  .addEventListener("click", (event) => {
    if (event.target.id === "studentRegisterModal") {
      closeStudentRegisterForm();
    }
  });

// =====================================
// HOC PHAN CUA TOI
// =====================================

let myRegistrations = [];

// TAI DANH SACH DANG KY

async function loadStudentRegistrations() {
  const errorElement = document.getElementById("myRegistrationError");

  errorElement.textContent = "";

  try {
    const profile = await apiRequest("/auth/me");

    const response = await apiRequest(
      `/students/${profile.studentId}/registrations`,
    );

    myRegistrations = Array.isArray(response) ? response : response.value;

    filterStudentRegistrations();
  } catch (error) {
    errorElement.textContent = error.message;
  }
}

// TIM KIEM VA LOC

function filterStudentRegistrations() {
  const keyword = document
    .getElementById("myRegistrationSearch")
    .value.trim()
    .toLowerCase();

  const status = document.getElementById("myRegistrationStatus").value;

  const filtered = myRegistrations.filter((item) => {
    const searchText = [item.courseCode, item.courseName, item.lecturer]
      .join(" ")
      .toLowerCase();

    const matchKeyword = searchText.includes(keyword);

    const matchStatus = status === "" || item.status === status;

    return matchKeyword && matchStatus;
  });

  document.getElementById("myRegistrationCount").textContent =
    `Hiển thị ${filtered.length}/${myRegistrations.length} học phần`;

  renderStudentRegistrations(filtered);
}

// HIEN THI BANG DANG KY

function renderStudentRegistrations(registrations) {
  const container = document.getElementById("studentRegistrationList");

  container.replaceChildren();

  if (registrations.length === 0) {
    container.textContent = "Không tìm thấy học phần phù hợp.";

    return;
  }

  const table = document.createElement("table");

  table.className = "student-registration-table";

  table.innerHTML = `
        <thead>
            <tr>
                <th>Mã HP</th>
                <th>Tên học phần</th>
                <th>Giảng viên</th>
                <th>Tín chỉ</th>
                <th>Ngày đăng ký</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
            </tr>
        </thead>

        <tbody></tbody>
    `;

  const tbody = table.querySelector("tbody");

  registrations.forEach((item) => {
    const row = document.createElement("tr");

    const values = [
      item.courseCode,

      item.courseName,

      item.lecturer,

      item.credits,

      new Date(item.createdAt).toLocaleString("vi-VN"),
    ];

    values.forEach((value) => {
      const cell = document.createElement("td");

      cell.textContent = value;

      row.appendChild(cell);
    });

    // TRANG THAI

    const statusCell = document.createElement("td");

    const status = document.createElement("span");

    status.className = "student-registration-status";

    if (item.status === "Registered") {
      status.textContent = "Đã đăng ký";

      status.classList.add("registered");
    } else if (item.status === "Cancelled") {
      status.textContent = "Đã hủy";

      status.classList.add("cancelled");
    } else {
      status.textContent = item.status;
    }

    statusCell.appendChild(status);

    row.appendChild(statusCell);

    // NUT HUY DANG KY

    const actionCell = document.createElement("td");

    if (item.status === "Registered") {
      const button = document.createElement("button");

      button.className = "student-cancel-button";

      button.textContent = "Hủy đăng ký";

      button.onclick = () => {
        openStudentCancelForm(item);
      };

      actionCell.appendChild(button);
    } else {
      actionCell.textContent = "—";
    }

    row.appendChild(actionCell);

    tbody.appendChild(row);
  });

  container.appendChild(table);
}

// DAT LAI BO LOC

function resetStudentRegistrationFilter() {
  document.getElementById("myRegistrationSearch").value = "";

  document.getElementById("myRegistrationStatus").value = "";

  filterStudentRegistrations();
}

// =====================================
// HUY DANG KY HOC PHAN
// =====================================

let selectedCancelRegistration = null;

let isCancelling = false;

// MO POPUP HUY

function openStudentCancelForm(registration) {
  if (isCancelling) {
    return;
  }

  selectedCancelRegistration = registration;

  document.getElementById("cancelCourseCode").textContent =
    registration.courseCode;

  document.getElementById("cancelCourseName").textContent =
    registration.courseName;

  document.getElementById("cancelCourseLecturer").textContent =
    "Giảng viên: " + registration.lecturer;

  document.getElementById("cancelCourseCredits").textContent =
    "Số tín chỉ: " + registration.credits;

  document.getElementById("studentCancelError").textContent = "";

  document.getElementById("studentCancelModal").hidden = false;
}

// DONG POPUP

function closeStudentCancelForm() {
  if (isCancelling) {
    return;
  }

  document.getElementById("studentCancelModal").hidden = true;

  selectedCancelRegistration = null;
}

// XAC NHAN HUY DANG KY

async function confirmStudentCancellation() {
  if (!selectedCancelRegistration || isCancelling) {
    return;
  }

  const registration = selectedCancelRegistration;

  const button = document.getElementById("confirmCancelButton");

  const errorElement = document.getElementById("studentCancelError");

  isCancelling = true;

  button.disabled = true;

  button.textContent = "Đang xử lý...";

  errorElement.textContent = "";

  try {
    await apiRequest(
      `/registrations/${registration.registrationId}`,

      "DELETE",
    );

    isCancelling = false;

    closeStudentCancelForm();

    showStudentToast("Hủy đăng ký thành công: " + registration.courseName);

    await Promise.all([
      loadStudentRegistrations(),

      loadStudentCourses(),

      loadStudentOverview(),
    ]);
  } catch (error) {
    errorElement.textContent = error.message;

    await loadStudentRegistrations();
  } finally {
    isCancelling = false;

    button.disabled = false;

    button.textContent = "Xác nhận hủy";
  }
}

// DONG POPUP KHI NHAN ESC

document.addEventListener("keydown", (event) => {
  if (event.key === "Escape") {
    closeStudentCancelForm();
  }
});

// DONG POPUP KHI BAM RA NGOAI

document
  .getElementById("studentCancelModal")
  .addEventListener("click", (event) => {
    if (event.target.id === "studentCancelModal") {
      closeStudentCancelForm();
    }
  });

// =====================================
// THONG TIN CA NHAN SINH VIEN
// =====================================

async function loadStudentProfile() {
  const errorElement = document.getElementById("studentProfileError");

  errorElement.textContent = "";

  try {
    const profile = await apiRequest("/auth/me");

    document.getElementById("profileDisplayName").textContent =
      profile.fullName;

    document.getElementById("profileSubtitle").textContent =
      `Sinh viên · ${profile.className}`;

    document.getElementById("profileStudentCode").textContent =
      profile.studentCode;

    document.getElementById("profileFullName").textContent = profile.fullName;

    document.getElementById("profileClassName").textContent = profile.className;

    document.getElementById("profileUsername").textContent = profile.username;

    document.getElementById("profileRole").textContent = "Sinh viên";

    document.getElementById("profileStatus").textContent = "Đang hoạt động";

    document.getElementById("studentUsername").textContent = profile.fullName;

    document.getElementById("studentWelcome").textContent =
      `Xin chào, ${profile.fullName}!`;

    const initials = profile.fullName
      .trim()
      .split(/\s+/)
      .slice(-2)
      .map((word) => word.charAt(0))
      .join("")
      .toUpperCase();

    document.getElementById("profileAvatar").textContent = initials || "SV";
  } catch (error) {
    errorElement.textContent = error.message;
  }
}
