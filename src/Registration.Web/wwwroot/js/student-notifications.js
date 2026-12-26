// =====================================
// THONG BAO CA NHAN SINH VIEN
// =====================================

let studentNotifications = [];

// KHOA LUU TRU RIENG CHO TUNG TAI KHOAN

function getStudentNotificationKey() {
  const user = getCurrentUser();

  return "student_notifications_" + user.username;
}

// LUU THONG BAO

function saveStudentNotifications() {
  sessionStorage.setItem(
    getStudentNotificationKey(),

    JSON.stringify(studentNotifications),
  );
}

// TAI THONG BAO

function loadStudentNotifications() {
  try {
    const data = sessionStorage.getItem(getStudentNotificationKey());

    studentNotifications = data ? JSON.parse(data) : [];

    if (!Array.isArray(studentNotifications)) {
      studentNotifications = [];
    }
  } catch {
    studentNotifications = [];
  }

  renderStudentNotifications();
}

// NHAN THONG BAO TU SIGNALR

async function receiveStudentNotification(event) {
  // Chong trung EventId
  if (studentNotifications.some((item) => item.eventId === event.eventId)) {
    return;
  }

  const notification = {
    eventId: event.eventId,

    eventType: event.eventType,

    courseId: event.courseId,

    courseName: "Học phần ID " + event.courseId,

    remainingSeats: event.remainingSeats,

    occurredAt: event.occurredAt,

    read: false,
  };

  // Luu ngay de tranh trung su kien
  studentNotifications.unshift(notification);

  saveStudentNotifications();

  renderStudentNotifications();

  // Lay ten hoc phan tu API

  try {
    const course = await apiRequest(`/courses/${event.courseId}`);

    notification.courseName = `${course.courseCode} - ${course.courseName}`;

    saveStudentNotifications();

    renderStudentNotifications();
  } catch (error) {
    console.error("Cannot load course name:", error);
  }
}

// HIEN THI THONG BAO

function renderStudentNotifications() {
  const container = document.getElementById("studentNotificationList");

  const unreadCount = studentNotifications.filter((item) => !item.read).length;

  document.getElementById("studentNotificationCount").textContent = unreadCount;

  document.getElementById("studentUnreadCount").textContent =
    `Bạn có ${unreadCount} thông báo chưa đọc`;

  container.replaceChildren();

  if (studentNotifications.length === 0) {
    container.textContent = "Chưa có thông báo mới.";

    return;
  }

  for (const item of studentNotifications) {
    const created = item.eventType === "RegistrationCreated";

    const card = document.createElement("div");

    card.className =
      "student-notification-item" + (!item.read ? " unread" : "");

    const icon = document.createElement("div");

    icon.className = "notification-icon " + (created ? "created" : "cancelled");

    icon.textContent = created ? "✓" : "×";

    const content = document.createElement("div");

    content.className = "notification-content";

    const title = document.createElement("h4");

    title.textContent = created
      ? "Đăng ký học phần thành công"
      : "Hủy đăng ký học phần thành công";

    const description = document.createElement("p");

    description.textContent = item.courseName;

    const time = document.createElement("span");

    time.className = "notification-time";

    time.textContent = new Date(item.occurredAt).toLocaleString("vi-VN");

    content.append(title, description, time);

    card.append(icon, content);

    if (!item.read) {
      const dot = document.createElement("span");

      dot.className = "notification-unread-dot";

      card.appendChild(dot);
    }

    container.appendChild(card);
  }
}

// DANH DAU TAT CA DA DOC

function markAllStudentNotificationsRead() {
  studentNotifications.forEach((item) => {
    item.read = true;
  });

  saveStudentNotifications();

  renderStudentNotifications();
}

// TAI KHI MO TRANG

document.addEventListener("DOMContentLoaded", () => {
  const user = getCurrentUser();

  if (getToken() && user?.role === "Student") {
    loadStudentNotifications();
  }
});
