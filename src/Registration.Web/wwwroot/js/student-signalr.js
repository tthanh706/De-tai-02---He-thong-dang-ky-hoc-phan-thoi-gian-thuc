// =====================================
// SIGNALR SINH VIEN
// =====================================

const STUDENT_HUB_URL = "http://localhost:8088/hubs/courses";

let studentConnection = null;

let studentJoinedCourses = new Set();

let studentRefreshTimer = null;

let studentRetryTimer = null;

// HIEN THI TRANG THAI KET NOI

function setStudentSignalRStatus(message, status) {
  const element = document.getElementById("studentSignalRStatus");

  element.className = "student-connection-status " + status;

  document.getElementById("studentSignalRText").textContent = message;
}

// THAM GIA CAC NHOM HOC PHAN

async function joinStudentCourseGroups() {
  const response = await apiRequest("/courses");

  const courses = Array.isArray(response) ? response : response.value;

  for (const course of courses) {
    if (!studentJoinedCourses.has(course.id)) {
      await studentConnection.invoke("JoinCourse", course.id);

      studentJoinedCourses.add(course.id);

      console.log("Joined course-" + course.id);
    }
  }
}

// CAP NHAT DU LIEU TU API

function refreshStudentRealtimeData() {
  clearTimeout(studentRefreshTimer);

  studentRefreshTimer = setTimeout(async () => {
    await Promise.all([
      loadStudentCourses(),

      loadStudentOverview(),

      loadStudentRegistrations(),
    ]);
  }, 300);
}

// KHOI TAO SIGNALR

function initializeStudentSignalR() {
  if (typeof signalR === "undefined") {
    setStudentSignalRStatus("Không tải được SignalR", "disconnected");

    return;
  }

  studentConnection = new signalR.HubConnectionBuilder()

    .withUrl(STUDENT_HUB_URL, {
      accessTokenFactory: () => getToken(),
    })

    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: () => 5000,
    })

    .build();

  // NHAN SU KIEN CAP NHAT HOC PHAN

  studentConnection.on("CourseUpdated", (event) => {
    console.log("CourseUpdated:", event);

    refreshStudentRealtimeData();
  });

  studentConnection.on("RegistrationNotification", async (event) => {
    console.log("RegistrationNotification:", event);

    await receiveStudentNotification(event);
  });

  // DANG KET NOI LAI

  studentConnection.onreconnecting(() => {
    studentJoinedCourses.clear();

    setStudentSignalRStatus("Đang kết nối lại...", "connecting");
  });

  // KET NOI LAI THANH CONG

  studentConnection.onreconnected(async () => {
    studentJoinedCourses.clear();

    try {
      await joinStudentCourseGroups();

      setStudentSignalRStatus("Đã kết nối", "connected");

      refreshStudentRealtimeData();
    } catch (error) {
      console.error(error);

      setStudentSignalRStatus("Lỗi theo dõi học phần", "disconnected");

      await studentConnection.stop();
    }
  });

  // MAT KET NOI

  studentConnection.onclose(() => {
    studentJoinedCourses.clear();

    setStudentSignalRStatus("Mất kết nối", "disconnected");

    scheduleStudentSignalRRetry();
  });

  startStudentSignalR();
}

// KET NOI SIGNALR

async function startStudentSignalR() {
  if (!studentConnection || !getToken()) {
    return;
  }

  if (studentConnection.state !== signalR.HubConnectionState.Disconnected) {
    return;
  }

  setStudentSignalRStatus("Đang kết nối...", "connecting");

  try {
    await studentConnection.start();

    studentJoinedCourses.clear();

    await joinStudentCourseGroups();

    setStudentSignalRStatus("Đã kết nối", "connected");

    refreshStudentRealtimeData();

    console.log("SignalR connected");
  } catch (error) {
    console.error("SignalR error:", error);

    setStudentSignalRStatus("Chưa kết nối", "disconnected");

    if (studentConnection.state !== signalR.HubConnectionState.Disconnected) {
      await studentConnection.stop();
    }

    scheduleStudentSignalRRetry();
  }
}

// THU KET NOI LAI

function scheduleStudentSignalRRetry() {
  clearTimeout(studentRetryTimer);

  studentRetryTimer = setTimeout(() => {
    startStudentSignalR();
  }, 5000);
}

// TU DONG KET NOI KHI MO TRANG

document.addEventListener("DOMContentLoaded", () => {
  const user = getCurrentUser();

  if (getToken() && user?.role === "Student") {
    initializeStudentSignalR();
  }
});
