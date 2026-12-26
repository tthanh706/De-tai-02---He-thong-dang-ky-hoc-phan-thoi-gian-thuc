// =====================================
// KIEM TRA QUYEN ADMIN
// =====================================

if (requireRole("Admin")) {
  initializeAdmin();
}

async function initializeAdmin() {
  try {
    const user = await apiRequest("/auth/me");

    if (user.role !== "Admin") {
      logout();
      return;
    }

    document.getElementById("adminUsername").textContent = user.username;

    await loadOverview();
  } catch (error) {
    showMessage(error.message, true);
  }
}

// =====================================
// THONG BAO
// =====================================

function showMessage(message, isError = false) {
  const element = document.getElementById("pageMessage");

  element.className = isError ? "message-error" : "message-success";

  element.textContent = message;
}

function clearMessage() {
  const element = document.getElementById("pageMessage");

  element.className = "";
  element.textContent = "";
}

// =====================================
// CHUYEN TRANG
// =====================================

async function showPage(page, button) {
  clearMessage();

  document.querySelectorAll(".dashboard-page").forEach((section) => {
    section.hidden = true;
  });

  document.querySelectorAll(".nav-item").forEach((item) => {
    item.classList.remove("active");
  });

  document.getElementById("page-" + page).hidden = false;

  button.classList.add("active");

  const titles = {
    overview: "Tổng quan hệ thống",
    courses: "Quản lý học phần",
    students: "Quản lý sinh viên",
    registrations: "Danh sách đăng ký",
    audit: "Lịch sử Audit",
  };

  document.getElementById("pageTitle").textContent = titles[page];

  try {
    switch (page) {
      case "overview":
        await loadOverview();
        break;

      case "courses":
        await loadCourses();
        break;

      case "students":
        await loadStudents();
        break;

      case "registrations":
        await loadRegistrations();
        break;

      case "audit":
        await loadAuditLogs();
        break;
    }
  } catch (error) {
    showMessage(error.message, true);
  }
}

// =====================================
// TAO BANG DU LIEU
// =====================================

function renderTable(elementId, headers, rows) {
  const container = document.getElementById(elementId);

  container.replaceChildren();

  if (rows.length === 0) {
    container.textContent = "Không có dữ liệu.";
    return;
  }

  const table = document.createElement("table");
  table.className = "data-table";

  const thead = table.createTHead();
  const headerRow = thead.insertRow();

  headers.forEach((header) => {
    const th = document.createElement("th");
    th.textContent = header;
    headerRow.appendChild(th);
  });

  const tbody = table.createTBody();

  rows.forEach((row) => {
    const tr = tbody.insertRow();

    row.forEach((value) => {
      const td = tr.insertCell();

      if (value instanceof Node) {
        td.appendChild(value);
      } else {
        td.textContent = value ?? "--";
      }
    });
  });

  container.appendChild(table);
}

function formatDate(value) {
  if (!value) return "--";

  return new Date(value).toLocaleString("vi-VN");
}

function createStatus(text, active) {
  const span = document.createElement("span");

  span.className = active ? "status-active" : "status-inactive";

  span.textContent = text;

  return span;
}

// =====================================
// TONG QUAN HE THONG
// =====================================

async function loadOverview() {
  const [stats, courses] = await Promise.all([
    apiRequest("/admin/statistics"),
    apiRequest("/admin/statistics/courses"),
  ]);

  document.getElementById("totalStudents").textContent =
    stats.totalStudents ?? stats.students ?? "--";

  document.getElementById("totalCourses").textContent =
    stats.totalCourses ?? stats.courses ?? "--";

  document.getElementById("totalRegistrations").textContent =
    stats.totalRegistrations ?? stats.registrations ?? "--";

  document.getElementById("lockedUsers").textContent =
    stats.lockedAccounts ?? "--";

  const rows = courses.map((course) => {
    const rate = Math.min(100, Math.max(0, Number(course.occupancyRate) || 0));

    const track = document.createElement("div");
    track.className = "progress-track";

    const fill = document.createElement("div");

    fill.className = course.isFull ? "progress-fill full" : "progress-fill";

    fill.style.width = rate + "%";

    track.appendChild(fill);

    return [
      course.courseCode,
      course.courseName,
      course.capacity,
      course.registeredCount,
      course.remainingSeats,
      track,
      rate + "%",
      createStatus(course.isFull ? "Hết chỗ" : "Còn chỗ", !course.isFull),
    ];
  });

  renderTable(
    "courseStatistics",
    [
      "Mã HP",
      "Tên học phần",
      "Sức chứa",
      "Đã đăng ký",
      "Còn lại",
      "Tiến độ",
      "Tỷ lệ",
      "Trạng thái",
    ],
    rows,
  );
}

// =====================================
// DANH SACH HOC PHAN
// =====================================

async function loadCourses() {
  const courses = await apiRequest("/admin/courses");

  renderTable(
    "courseList",
    [
      "ID",
      "Mã HP",
      "Tên học phần",
      "Giảng viên",
      "Tín chỉ",
      "Sức chứa",
      "Đã đăng ký",
      "Còn lại",
      "Thao tác",
    ],
    courses.map((course) => {
      const actions = document.createElement("div");
      actions.className = "action-group";

      const editButton = document.createElement("button");

      editButton.className = "btn-secondary btn-small";
      editButton.textContent = "Chỉnh sửa";

      editButton.onclick = () => {
        openEditCourseForm(course);
      };

      actions.appendChild(editButton);

      const capacityButton = document.createElement("button");

      capacityButton.className = "btn-secondary btn-small";

      capacityButton.textContent = "Sức chứa";

      capacityButton.onclick = () => {
        openCapacityForm(course);
      };

      actions.appendChild(capacityButton);

      return [
        course.id,
        course.courseCode,
        course.courseName,
        course.lecturer,
        course.credits,
        course.capacity,
        course.registeredCount,
        course.capacity - course.registeredCount,
        actions,
      ];
    }),
  );
}

// =====================================
// DANH SACH SINH VIEN
// =====================================

async function loadStudents() {
  const students = await apiRequest("/admin/students");

  renderTable(
    "studentList",
    [
      "ID",
      "Mã sinh viên",
      "Họ và tên",
      "Lớp",
      "Tài khoản",
      "Trạng thái",
      "Thao tác",
    ],
    students.map((student) => {
      const actions = document.createElement("div");
      actions.className = "action-group";

      const editButton = document.createElement("button");

      editButton.className = "btn-secondary btn-small";
      editButton.textContent = "Chỉnh sửa";

      editButton.onclick = () => {
        openEditStudentForm(student);
      };

      actions.appendChild(editButton);

      if (student.isActive === true || student.isActive === false) {
        const statusButton = document.createElement("button");

        statusButton.className = student.isActive
          ? "btn-danger btn-small"
          : "btn-secondary btn-small";

        statusButton.textContent = student.isActive
          ? "Khóa tài khoản"
          : "Mở khóa";

        statusButton.onclick = () => {
          openStudentStatusForm(student);
        };

        actions.appendChild(statusButton);
      }

      return [
        student.id,
        student.studentCode,
        student.fullName,
        student.className,
        student.username,

        createStatus(
          student.isActive === true
            ? "Hoạt động"
            : student.isActive === false
              ? "Đã khóa"
              : "Chưa có tài khoản",
          student.isActive === true,
        ),

        actions,
      ];
    }),
  );
}

// =====================================
// DANH SACH DANG KY
// =====================================

// =====================================
// DANH SACH DANG KY HOC PHAN
// =====================================

let allRegistrations = [];

async function loadRegistrations() {
  try {
    allRegistrations = await apiRequest("/admin/registrations");

    filterRegistrations();
  } catch (error) {
    showMessage(error.message, true);
  }
}

// =====================================
// TIM KIEM VA LOC DANH SACH
// =====================================

function filterRegistrations() {
  const keyword = document
    .getElementById("registrationSearch")
    .value.trim()
    .toLowerCase();

  const status = document.getElementById("registrationStatus").value;

  const filtered = allRegistrations.filter((item) => {
    const searchText = [
      item.studentCode,
      item.fullName,
      item.className,
      item.courseCode,
      item.courseName,
    ]
      .join(" ")
      .toLowerCase();

    const matchKeyword = searchText.includes(keyword);

    const matchStatus = status === "" || item.status === status;

    return matchKeyword && matchStatus;
  });

  document.getElementById("registrationResultCount").textContent =
    `Hiển thị ${filtered.length}/${allRegistrations.length} lượt đăng ký`;

  renderRegistrations(filtered);
}

// =====================================
// HIEN THI BANG DANG KY
// =====================================

function renderRegistrations(registrations) {
  if (registrations.length === 0) {
    document.getElementById("registrationList").innerHTML = `
                <div class="empty-state">
                    Không tìm thấy lượt đăng ký phù hợp.
                </div>
            `;

    return;
  }

  renderTable(
    "registrationList",
    [
      "ID",
      "Mã SV",
      "Họ và tên",
      "Lớp",
      "Mã HP",
      "Tên học phần",
      "Tín chỉ",
      "Thời gian đăng ký",
      "Trạng thái",
    ],

    registrations.map((item) => [
      item.registrationId,

      item.studentCode,

      item.fullName,

      item.className,

      item.courseCode,

      item.courseName,

      item.credits,

      item.createdAt ? new Date(item.createdAt).toLocaleString("vi-VN") : "--",

      createStatus(
        item.status === "Registered"
          ? "Đã đăng ký"
          : item.status === "Cancelled"
            ? "Đã hủy"
            : item.status,

        item.status === "Registered",
      ),
    ]),
  );
}

// =====================================
// DAT LAI BO LOC
// =====================================

function resetRegistrationFilter() {
  document.getElementById("registrationSearch").value = "";

  document.getElementById("registrationStatus").value = "";

  filterRegistrations();
}

// =====================================
// LICH SU AUDIT
// =====================================

// =====================================
// LICH SU AUDIT
// =====================================

let allAuditLogs = [];

async function loadAuditLogs() {
  try {
    const response = await apiRequest("/admin/audit-logs");

    allAuditLogs = Array.isArray(response) ? response : response.value;

    filterAuditLogs();
  } catch (error) {
    showMessage(error.message, true);
  }
}

// =====================================
// TIM KIEM VA LOC SU KIEN
// =====================================

function filterAuditLogs() {
  const keyword = document
    .getElementById("auditSearch")
    .value.trim()
    .toLowerCase();

  const eventType = document.getElementById("auditEventType").value;

  const filtered = allAuditLogs.filter((item) => {
    const searchText = [
      item.id,
      item.eventId,
      item.eventType,
      item.registrationId,
      item.studentId,
      item.courseId,
      item.eventType === "RegistrationCreated"
        ? "Đăng ký học phần"
        : "Hủy đăng ký",
    ]
      .join(" ")
      .toLowerCase();

    const matchKeyword = searchText.includes(keyword);

    const matchEvent = eventType === "" || item.eventType === eventType;

    return matchKeyword && matchEvent;
  });

  document.getElementById("auditResultCount").textContent =
    `Hiển thị ${filtered.length}/${allAuditLogs.length} sự kiện`;

  renderAuditLogs(filtered);
}

// =====================================
// HIEN THI BANG AUDIT
// =====================================

function renderAuditLogs(logs) {
  if (logs.length === 0) {
    document.getElementById("auditList").innerHTML = `
                <div class="empty-state">
                    Không tìm thấy sự kiện phù hợp.
                </div>
            `;

    return;
  }

  renderTable(
    "auditList",
    [
      "ID",
      "Loại sự kiện",
      "ID đăng ký",
      "ID sinh viên",
      "ID học phần",
      "Chỗ còn lại",
      "Thời gian phát sinh",
      "Thời gian xử lý",
    ],

    logs.map((item) => [
      item.id,

      createStatus(
        item.eventType === "RegistrationCreated"
          ? "Đăng ký học phần"
          : item.eventType === "RegistrationCancelled"
            ? "Hủy đăng ký"
            : item.eventType,

        item.eventType === "RegistrationCreated",
      ),

      item.registrationId,

      item.studentId,

      item.courseId,

      item.remainingSeats,

      item.occurredAt
        ? new Date(item.occurredAt).toLocaleString("vi-VN")
        : "--",

      item.processedAt
        ? new Date(item.processedAt).toLocaleString("vi-VN")
        : "--",
    ]),
  );
}

// =====================================
// DAT LAI BO LOC AUDIT
// =====================================

function resetAuditFilter() {
  document.getElementById("auditSearch").value = "";

  document.getElementById("auditEventType").value = "";

  filterAuditLogs();
}

// =====================================
// THEM HOC PHAN BANG POPUP
// =====================================

function openCourseForm() {
  clearMessage();

  document.getElementById("courseForm").reset();

  document.getElementById("courseId").value = "";

  document.getElementById("courseFormError").textContent = "";

  document.getElementById("courseFormTitle").textContent = "Thêm học phần mới";

  document.getElementById("courseCode").disabled = false;

  document.getElementById("capacityGroup").hidden = false;

  document.getElementById("courseCapacity").disabled = false;

  document.getElementById("courseFormContainer").hidden = false;

  document.body.style.overflow = "hidden";

  document.getElementById("courseCode").focus();
}

function closeCourseForm() {
  document.getElementById("courseFormContainer").hidden = true;

  document.body.style.overflow = "";
}

// =====================================
// LUU HOC PHAN MOI
// =====================================

async function saveCourse(event) {
  event.preventDefault();

  const errorElement = document.getElementById("courseFormError");

  const submitButton = event.target.querySelector('button[type="submit"]');

  const courseId = document.getElementById("courseId").value;

  const isEdit = courseId !== "";

  errorElement.textContent = "";

  const course = {
    courseName: document.getElementById("courseName").value.trim(),

    lecturer: document.getElementById("courseLecturer").value.trim(),

    credits: Number(document.getElementById("courseCredits").value),
  };

  submitButton.disabled = true;
  submitButton.textContent = "Đang lưu...";

  try {
    if (isEdit) {
      await apiRequest(`/admin/courses/${courseId}`, "PUT", course);
    } else {
      course.courseCode = document.getElementById("courseCode").value.trim();

      course.capacity = Number(document.getElementById("courseCapacity").value);

      await apiRequest("/admin/courses", "POST", course);
    }
  } catch (error) {
    errorElement.textContent = error.message;
    return;
  } finally {
    submitButton.disabled = false;
    submitButton.textContent = "Lưu học phần";
  }

  closeCourseForm();

  showMessage(
    isEdit ? "Cập nhật học phần thành công!" : "Thêm học phần thành công!",
  );

  try {
    await loadCourses();
  } catch (error) {
    showMessage("Đã lưu nhưng chưa tải lại được danh sách.", true);
  }
}

// =====================================
// DONG POPUP BANG PHIM ESC
// =====================================

document.addEventListener("keydown", function (event) {
  const modal = document.getElementById("courseFormContainer");

  if (event.key === "Escape" && !modal.hidden) {
    closeCourseForm();
  }
});

// =====================================
// DONG POPUP KHI NHAN BEN NGOAI
// =====================================

document
  .getElementById("courseFormContainer")
  .addEventListener("click", function (event) {
    if (event.target === this) {
      closeCourseForm();
    }
  });

function openEditCourseForm(course) {
  openCourseForm();

  document.getElementById("courseFormTitle").textContent = "Chỉnh sửa học phần";

  document.getElementById("courseId").value = course.id;

  document.getElementById("courseCode").value = course.courseCode;

  document.getElementById("courseCode").disabled = true;

  document.getElementById("courseName").value = course.courseName;

  document.getElementById("courseLecturer").value = course.lecturer;

  document.getElementById("courseCredits").value = course.credits;

  document.getElementById("capacityGroup").hidden = true;

  document.getElementById("courseCapacity").disabled = true;

  document.getElementById("courseName").focus();
}

// =====================================
// MO POPUP THAY DOI SUC CHUA
// =====================================

function openCapacityForm(course) {
  clearMessage();

  document.getElementById("capacityError").textContent = "";

  document.getElementById("capacityCourseId").value = course.id;

  document.getElementById("capacityCourseName").textContent =
    course.courseCode + " - " + course.courseName;

  document.getElementById("currentCapacity").textContent = course.capacity;

  document.getElementById("currentRegistered").textContent =
    course.registeredCount;

  document.getElementById("newCapacity").value = course.capacity;

  document.getElementById("capacityModal").hidden = false;

  document.body.style.overflow = "hidden";

  document.getElementById("newCapacity").focus();
}

// =====================================
// DONG POPUP
// =====================================

function closeCapacityForm() {
  document.getElementById("capacityModal").hidden = true;

  document.body.style.overflow = "";
}

// =====================================
// CAP NHAT SUC CHUA QUA API VA GRPC
// =====================================

async function saveCapacity(event) {
  event.preventDefault();

  const courseId = document.getElementById("capacityCourseId").value;

  const newCapacity = Number(document.getElementById("newCapacity").value);

  const registeredCount = Number(
    document.getElementById("currentRegistered").textContent,
  );

  const errorElement = document.getElementById("capacityError");

  const submitButton = event.target.querySelector('button[type="submit"]');

  errorElement.textContent = "";

  if (!Number.isInteger(newCapacity) || newCapacity <= 0) {
    errorElement.textContent = "Sức chứa phải là số nguyên lớn hơn 0.";

    return;
  }

  if (newCapacity < registeredCount) {
    errorElement.textContent =
      "Sức chứa không được nhỏ hơn số sinh viên đã đăng ký.";

    return;
  }

  submitButton.disabled = true;
  submitButton.textContent = "Đang cập nhật...";

  try {
    await apiRequest(`/admin/courses/${courseId}/capacity`, "PUT", {
      capacity: newCapacity,
    });
  } catch (error) {
    errorElement.textContent = error.message;
    return;
  } finally {
    submitButton.disabled = false;
    submitButton.textContent = "Cập nhật";
  }

  closeCapacityForm();

  showMessage("Cập nhật sức chứa thành công!");

  try {
    await loadCourses();
  } catch (error) {
    showMessage("Đã cập nhật nhưng chưa tải lại được danh sách.", true);
  }
}

// =====================================
// DONG POPUP BANG ESC
// =====================================

document.addEventListener("keydown", function (event) {
  const modal = document.getElementById("capacityModal");

  if (event.key === "Escape" && !modal.hidden) {
    closeCapacityForm();
  }
});

// =====================================
// DONG POPUP KHI NHAN BEN NGOAI
// =====================================

document
  .getElementById("capacityModal")
  .addEventListener("click", function (event) {
    if (event.target === this) {
      closeCapacityForm();
    }
  });

// =====================================
// MO FORM THEM SINH VIEN
// =====================================

function openStudentForm() {
  clearMessage();

  document.getElementById("studentForm").reset();

  document.getElementById("studentId").value = "";

  document.getElementById("studentFormError").textContent = "";

  document.getElementById("studentFormTitle").textContent =
    "Thêm sinh viên mới";

  document.getElementById("studentCode").disabled = false;

  document.getElementById("studentPasswordGroup").hidden = false;

  document.getElementById("studentPassword").disabled = false;

  document.getElementById("studentFormContainer").hidden = false;

  document.body.style.overflow = "hidden";

  document.getElementById("studentCode").focus();
}

// =====================================
// DONG FORM SINH VIEN
// =====================================

function closeStudentForm() {
  document.getElementById("studentFormContainer").hidden = true;

  document.getElementById("studentPassword").value = "";

  document.body.style.overflow = "";
}

// =====================================
// MO FORM CHINH SUA SINH VIEN
// =====================================

function openEditStudentForm(student) {
  openStudentForm();

  document.getElementById("studentFormTitle").textContent =
    "Chỉnh sửa sinh viên";

  document.getElementById("studentId").value = student.id;

  document.getElementById("studentCode").value = student.studentCode;

  document.getElementById("studentCode").disabled = true;

  document.getElementById("studentFullName").value = student.fullName;

  document.getElementById("studentClassName").value = student.className;

  document.getElementById("studentPasswordGroup").hidden = true;

  document.getElementById("studentPassword").disabled = true;

  document.getElementById("studentFullName").focus();
}

// =====================================
// THEM VA CAP NHAT SINH VIEN
// =====================================

async function saveStudent(event) {
  event.preventDefault();

  const studentId = document.getElementById("studentId").value;

  const isEdit = studentId !== "";

  const errorElement = document.getElementById("studentFormError");

  const submitButton = event.target.querySelector('button[type="submit"]');

  errorElement.textContent = "";

  const student = {
    fullName: document.getElementById("studentFullName").value.trim(),

    className: document.getElementById("studentClassName").value.trim(),
  };

  submitButton.disabled = true;
  submitButton.textContent = "Đang lưu...";

  try {
    if (isEdit) {
      await apiRequest(`/admin/students/${studentId}`, "PUT", student);
    } else {
      student.studentCode = document.getElementById("studentCode").value.trim();

      student.password = document.getElementById("studentPassword").value;

      await apiRequest("/admin/students", "POST", student);
    }
  } catch (error) {
    errorElement.textContent = error.message;
    return;
  } finally {
    submitButton.disabled = false;
    submitButton.textContent = "Lưu sinh viên";
  }

  closeStudentForm();

  showMessage(
    isEdit
      ? "Cập nhật sinh viên thành công!"
      : "Thêm sinh viên và tạo tài khoản thành công!",
  );

  try {
    await loadStudents();
  } catch (error) {
    showMessage("Đã lưu nhưng chưa tải lại được danh sách.", true);
  }
}

// =====================================
// DONG POPUP BANG ESC
// =====================================

document.addEventListener("keydown", function (event) {
  const modal = document.getElementById("studentFormContainer");

  if (event.key === "Escape" && !modal.hidden) {
    closeStudentForm();
  }
});

// =====================================
// DONG POPUP KHI NHAN BEN NGOAI
// =====================================

document
  .getElementById("studentFormContainer")
  .addEventListener("click", function (event) {
    if (event.target === this) {
      closeStudentForm();
    }
  });

// =====================================
// MO POPUP XAC NHAN TRANG THAI
// =====================================

function openStudentStatusForm(student) {
  clearMessage();

  const newStatus = !student.isActive;

  document.getElementById("statusStudentId").value = student.id;

  document.getElementById("statusNewValue").value = String(newStatus);

  document.getElementById("studentStatusError").textContent = "";

  document.getElementById("studentStatusTitle").textContent = newStatus
    ? "Mở khóa tài khoản"
    : "Khóa tài khoản";

  document.getElementById("studentStatusMessage").textContent = newStatus
    ? `Bạn có muốn mở khóa tài khoản ${student.username} của sinh viên ${student.fullName} không?`
    : `Bạn có muốn khóa tài khoản ${student.username} của sinh viên ${student.fullName} không? Sinh viên sẽ không thể đăng nhập hoặc sử dụng hệ thống.`;

  document.getElementById("confirmStatusButton").textContent = newStatus
    ? "Mở khóa"
    : "Khóa tài khoản";

  document.getElementById("studentStatusModal").hidden = false;

  document.body.style.overflow = "hidden";
}

// =====================================
// DONG POPUP
// =====================================

function closeStudentStatusForm() {
  document.getElementById("studentStatusModal").hidden = true;

  document.body.style.overflow = "";
}

// =====================================
// CAP NHAT TRANG THAI TAI KHOAN
// =====================================

async function saveStudentStatus(event) {
  event.preventDefault();

  const studentId = document.getElementById("statusStudentId").value;

  const isActive = document.getElementById("statusNewValue").value === "true";

  const errorElement = document.getElementById("studentStatusError");

  const submitButton = document.getElementById("confirmStatusButton");

  errorElement.textContent = "";

  submitButton.disabled = true;
  submitButton.textContent = "Đang xử lý...";

  try {
    await apiRequest(`/admin/students/${studentId}/status`, "PUT", {
      isActive: isActive,
    });
  } catch (error) {
    errorElement.textContent = error.message;
    return;
  } finally {
    submitButton.disabled = false;

    submitButton.textContent = isActive ? "Mở khóa" : "Khóa tài khoản";
  }

  closeStudentStatusForm();

  showMessage(
    isActive ? "Mở khóa tài khoản thành công!" : "Khóa tài khoản thành công!",
  );

  try {
    await loadStudents();
  } catch (error) {
    showMessage("Đã cập nhật nhưng chưa tải lại được danh sách.", true);
  }
}

// =====================================
// DONG POPUP BANG ESC
// =====================================

document.addEventListener("keydown", function (event) {
  const modal = document.getElementById("studentStatusModal");

  if (event.key === "Escape" && !modal.hidden) {
    closeStudentStatusForm();
  }
});

// =====================================
// DONG POPUP KHI NHAN BEN NGOAI
// =====================================

document
  .getElementById("studentStatusModal")
  .addEventListener("click", function (event) {
    if (event.target === this) {
      closeStudentStatusForm();
    }
  });
