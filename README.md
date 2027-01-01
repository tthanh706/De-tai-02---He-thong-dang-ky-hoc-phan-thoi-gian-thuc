Đề tài 02 - Hệ thống đăng ký học phần thời gian thực
Thông tin sinh viên

- Họ và tên: Trương Thị Hạnh
- Mã sinh viên: DTC245200061
- Lớp: CNTT K23A
- Học phần: Phát triển ứng dụng phân tán
- Trường: Đại học Công nghệ thông tin và Truyền thông - Đại học Thái Nguyên

1. Giới thiệu
   Hệ thống đăng ký học phần thời gian thực được xây dựng
   theo kiến trúc ứng dụng phân tán, hỗ trợ sinh viên tra cứu,
   đăng ký và hủy đăng ký học phần.

Hệ thống sử dụng REST API, gRPC, RabbitMQ và SignalR
để giao tiếp giữa các thành phần, xử lý sự kiện bất đồng bộ
và cập nhật dữ liệu theo thời gian thực. 2. Công nghệ sử dụng

- C# / .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- gRPC
- RabbitMQ
- SignalR
- JWT Authentication
- HTML, CSS, JavaScript
- Docker và Docker Compose
- Git và GitHub

3. Cấu trúc dự án
   CourseRegistration/
   ├── src/
   │ ├── Registration.Api/
   │ ├── CourseCapacity.Service/
   │ ├── Notification.Service/
   │ ├── Audit.Worker/
   │ ├── Registration.Contracts/
   │ └── Registration.Web/
   ├── database/
   │ └── audit.sql
   ├── docker-compose.yml
   ├── .env.example
   └── README.md
4. Kiến trúc hệ thống

```mermaid
flowchart TD
    A[Admin / Student] --> B[Registration Web]
    B -->|REST API + JWT| C[Registration API]
    C -->|gRPC| D[Course Capacity Service]
    C --> E[(PostgreSQL)]
    D --> E
    C -->|Luu su kien Outbox| E
    E -->|Su kien cho gui| I[Outbox Publisher Worker]
    I -->|Publish Event| F[RabbitMQ]
    F --> G[Audit Worker]
    F --> H[Notification Service]
    G --> E
    H -->|SignalR| B
    H -->|Validate Account| C
```

Registration API

- Xác thực và phân quyền người dùng.
- Quản lý học phần và sinh viên.
- Tiếp nhận yêu cầu đăng ký và hủy học phần.
- Gọi gRPC để xử lý sức chứa.
- Lưu sự kiện đăng ký và hủy đăng ký vào Transactional Outbox.
- Outbox Publisher Worker phát sự kiện qua RabbitMQ và thử lại khi gặp lỗi.
- Cung cấp dữ liệu thống kê và lịch sử Audit.
  Course Capacity Service
- Cung cấp dịch vụ gRPC.
- Kiểm tra sức chứa học phần.
- Cập nhật số lượng đăng ký.
- Hỗ trợ kiểm soát đăng ký đồng thời.
- Ngăn đăng ký vượt quá sức chứa.
  Notification Service
- Tiêu thụ sự kiện từ RabbitMQ.
- Cung cấp SignalR Hub.
- Cập nhật số chỗ theo thời gian thực.
- Gửi thông báo riêng cho sinh viên.
- Kiểm tra JWT và trạng thái tài khoản khi kết nối.
  Audit Worker
- Tiêu thụ sự kiện đăng ký và hủy đăng ký.
- Lưu lịch sử xử lý vào PostgreSQL.
- Chống ghi trùng sự kiện bằng EventId.
- ACK sau khi xử lý thành công.
  Registration Web
- Giao diện đăng nhập.
- Giao diện quản trị viên.
- Giao diện sinh viên.
- Giao tiếp với REST API.
- Nhận thông báo qua SignalR.
  Registration Contracts
  Chứa các DTO, hợp đồng gRPC, cấu trúc sự kiện
  và cấu hình RabbitMQ dùng chung giữa các service.

5. Chức năng hệ thống
   5.1. Xác thực và phân quyền

- Đăng nhập bằng tài khoản và mật khẩu.
- Mật khẩu được lưu dưới dạng hash.
- Xác thực bằng JWT.
- Phân quyền Admin và Student.
- Kiểm tra trạng thái tài khoản.
- Ngăn truy cập trái phép vào API quản trị.
  5.2. Chức năng quản trị viên
- Xem thống kê tổng quan.
- Xem danh sách học phần.
- Thêm học phần.
- Cập nhật thông tin học phần.
- Thay đổi sức chứa thông qua gRPC.
- Xem danh sách sinh viên.
- Thêm và cập nhật sinh viên.
- Khóa và mở khóa tài khoản sinh viên.
- Xem danh sách đăng ký học phần.
- Xem lịch sử Audit.
  5.3. Chức năng sinh viên
- Xem thông tin tổng quan.
- Tra cứu và tìm kiếm học phần.
- Xem số chỗ còn lại.
- Đăng ký học phần.
- Hủy đăng ký học phần.
- Xem danh sách học phần đã đăng ký.
- Xem tổng số tín chỉ.
- Nhận thông báo cá nhân.
- Đánh dấu thông báo đã đọc.
- Xem thông tin cá nhân.
- Đăng xuất.
  5.4. Xử lý nghiệp vụ
- Ngăn đăng ký trùng học phần.
- Ngăn đăng ký khi học phần hết chỗ.
- Trả lại chỗ trống khi hủy đăng ký.
- Kiểm soát sức chứa học phần.
- Không cho giảm sức chứa xuống thấp hơn
  số lượng sinh viên đã đăng ký.
- Phát sự kiện đăng ký và hủy đăng ký.
  5.5. Xử lý bất đồng bộ
- Sử dụng RabbitMQ Topic Exchange.
- Notification Service nhận sự kiện thông báo.
- Audit Worker nhận sự kiện ghi lịch sử.
- Sử dụng cơ chế ACK và NACK.
- Hỗ trợ xử lý lại sự kiện khi gặp lỗi phù hợp.
- Chống ghi trùng dữ liệu Audit bằng EventId.
- Lưu sự kiện cùng transaction với dữ liệu đăng ký trong Registration API.
- Tự động thử gửi lại sự kiện chưa phát thành công qua Outbox Publisher Worker.
  5.6. Cập nhật thời gian thực
- Tự động kết nối SignalR.
- Theo dõi các nhóm học phần.
- Cập nhật số chỗ khi có sinh viên đăng ký hoặc hủy.
- Gửi thông báo riêng đến từng sinh viên.
- Tự động kết nối lại khi mất kết nối.
- Tham gia lại nhóm học phần sau khi kết nối lại.

6. REST API
   Xác thực
   Method Endpoint Chức năng
   POST /auth/login Đăng nhập
   GET /auth/me Thông tin tài khoản
   Học phần và đăng ký
   Method Endpoint Chức năng
   GET /courses Danh sách học phần
   GET /courses/{id} Chi tiết học phần
   POST /registrations Đăng ký học phần
   DELETE /registrations/{id} Hủy đăng ký
   GET /students/{id}/registrations Danh sách đăng ký của sinh viên
   Quản lý học phần
   Method Endpoint Chức năng
   GET /admin/courses Danh sách học phần
   POST /admin/courses Thêm học phần
   PUT /admin/courses/{id} Cập nhật học phần
   PUT /admin/courses/{id}/capacity Cập nhật sức chứa
   Quản lý sinh viên
   Method Endpoint Chức năng
   GET /admin/students Danh sách sinh viên
   POST /admin/students Thêm sinh viên
   PUT /admin/students/{id} Cập nhật sinh viên
   PUT /admin/students/{id}/status Khóa hoặc mở khóa tài khoản
   Thống kê và lịch sử
   Method Endpoint Chức năng
   GET /admin/statistics Thống kê tổng quan
   GET /admin/statistics/courses Thống kê học phần
   GET /admin/registrations Danh sách đăng ký
   GET /admin/audit-logs Lịch sử Audit
7. Giao tiếp gRPC
   Hợp đồng gRPC được định nghĩa tại:

src/Registration.Contracts/Protos/capacity.proto

Registration API sử dụng gRPC để giao tiếp
với Course Capacity Service.

Các nghiệp vụ chính:

- Kiểm tra khả năng đăng ký học phần.
- Cập nhật số lượng đăng ký.
- Hoàn trả chỗ khi hủy đăng ký.
- Cập nhật sức chứa học phần.
  Phương thức UpdateCapacity hỗ trợ quản trị viên
  thay đổi sức chứa và kiểm tra các ràng buộc nghiệp vụ.

8. Cấu hình RabbitMQ
   Exchange

- Name: registration.events
- Type: topic
  Queue
- registration.notification.queue
- registration.audit.queue
  Routing Key
- registration.created
- registration.cancelled
  Binding Key
- registration.\*
  Cấu trúc sự kiện
  RegistrationEvent bao gồm:
- EventId
- EventType
- RegistrationId
- StudentId
- CourseId
- RemainingSeats
- OccurredAt
  Luồng xử lý

1. Sinh viên gửi yêu cầu đăng ký hoặc hủy.
2. Registration API xử lý nghiệp vụ.
3. Registration API lưu thay đổi đăng ký và sự kiện Outbox trong cùng transaction PostgreSQL.
4. Outbox Publisher Worker đọc sự kiện chưa gửi, phát qua RabbitMQ và cập nhật PublishedAt khi gửi thành công.
5. Audit Worker nhận và lưu lịch sử.
6. Notification Service nhận sự kiện.
7. Notification Service gửi dữ liệu qua SignalR.
8. Consumer ACK sau khi xử lý thành công.
   Khi RabbitMQ gặp sự cố, sự kiện chưa gửi vẫn được lưu trong OutboxMessages và worker thử lại sau khoảng 5 giây khi gặp lỗi.
9. SignalR
   Hub

- Service: Notification.Service
- URL: http://localhost:8088/hubs/courses
  Nhóm học phần
  course-{courseId}

Client sử dụng JoinCourse và LeaveCourse
để tham gia hoặc rời nhóm học phần.
Nhóm sinh viên
student-{studentId}

Sinh viên được tự động đưa vào nhóm cá nhân
dựa trên StudentId trong JWT đã xác thực.
Sự kiện

- CourseUpdated: cập nhật số chỗ học phần.
- RegistrationNotification: thông báo cá nhân.
  Bảo mật
- Xác thực chữ ký và thời hạn JWT.
- Kiểm tra Issuer và Audience.
- Yêu cầu vai trò Student.
- Kiểm tra StudentId trong token.
- Gọi Registration API để xác minh tài khoản.
- Từ chối kết nối mới của tài khoản bị khóa.
- Đóng kết nối khi JWT hết hạn.
- Cấu hình CORS cho Registration Web.

10. Cơ sở dữ liệu
    Hệ quản trị cơ sở dữ liệu: PostgreSQL.

Tên cơ sở dữ liệu: registration_db.

Các bảng chính:

- Courses: thông tin học phần.
- Students: thông tin sinh viên.
- Registrations: thông tin đăng ký.
- Users: tài khoản và phân quyền.
- AuditLogs: lịch sử xử lý sự kiện.
- OutboxMessages: sự kiện chờ phát, số lần thử gửi và thời điểm phát thành công.
- \_\_EFMigrationsHistory: lịch sử migration.

11. Hướng dẫn cài đặt
    11.1. Yêu cầu môi trường

- Docker Desktop và Docker Compose
- Git
- Trình duyệt web
- .NET SDK 10 và dotnet-ef (nếu phát triển hoặc chạy thủ công)
  11.2. Cấu hình môi trường
  Sao chép cấu hình mẫu nếu chưa có file .env:
  Copy-Item .env.example .env
  Cập nhật các giá trị trong .env theo cấu hình dự án, bao gồm thông tin PostgreSQL, RabbitMQ, JWT và mật khẩu tài khoản mẫu nếu bật seeding. Không đưa file .env hoặc bí mật thật lên GitHub.

Đặt SEED_DEMO_DATA=true nếu muốn khởi tạo dữ liệu mẫu trên cơ sở dữ liệu mới. Khi đã có tài khoản, hệ thống bỏ qua bước tạo dữ liệu mẫu. 12. Hướng dẫn chạy hệ thống
12.1. Triển khai toàn bộ bằng Docker Compose (khuyến nghị)
docker compose up -d --build
docker compose ps
Docker Compose khởi động PostgreSQL, RabbitMQ, Course Capacity Service, Registration API, Notification Service, Audit Worker và Registration Web trên mạng nội bộ. Registration API tự động thực hiện migration và khởi tạo bảng AuditLogs theo cấu hình triển khai. Health Check hỗ trợ kiểm tra trạng thái và thứ tự khởi động dịch vụ.

Truy cập giao diện: http://localhost:8089

Kiểm tra log:
docker compose logs --tail=100 registration-api
docker compose logs --tail=100 audit-worker
docker compose logs --tail=100 notification-service
Dừng hệ thống (giữ lại volume dữ liệu):
docker compose down
Không sử dụng docker compose down -v nếu muốn giữ dữ liệu.
12.2. Chạy thủ công trong môi trường phát triển (tùy chọn)
Dừng các container ứng dụng và chỉ khởi động hạ tầng trước khi cấu hình chạy thủ công:
docker compose down
docker compose up -d postgres rabbitmq
Cấu hình kết nối cơ sở dữ liệu
Cấu hình ConnectionStrings:DefaultConnection
cho các service sử dụng PostgreSQL.

Thông tin kết nối mặc định:

- Host: 127.0.0.1
- Port: 5434
- Database: registration_db
- Username: registration_user
  Mật khẩu phải phù hợp với cấu hình Docker Compose.

Sử dụng User Secrets hoặc biến môi trường
để lưu thông tin nhạy cảm.
Cấu hình RabbitMQ

- HostName: 127.0.0.1
- Port: 5673
- UserName: registration_admin
- VirtualHost: /
  Cấu hình mật khẩu RabbitMQ cho Registration API,
  Audit Worker và Notification Service.
  Cấu hình JWT
  JWT được sử dụng chung giữa Registration API
  và Notification Service.

Tạo khóa bí mật:
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$jwtKey = [Convert]::ToBase64String($bytes)
Lưu khóa JWT:
dotnet user-secrets set "Jwt:Key" "$jwtKey" --project src/Registration.Api

dotnet user-secrets set "Jwt:Key" "$jwtKey" --project src/Notification.Service

Remove-Variable jwtKey
Cấu hình Issuer và Audience:
dotnet user-secrets set "Jwt:Issuer" "CourseRegistration" --project src/Registration.Api

dotnet user-secrets set "Jwt:Audience" "CourseRegistrationClient" --project src/Registration.Api

dotnet user-secrets set "Jwt:Issuer" "CourseRegistration" --project src/Notification.Service

dotnet user-secrets set "Jwt:Audience" "CourseRegistrationClient" --project src/Notification.Service
Cấu hình tài khoản mẫu
Thiết lập mật khẩu khởi tạo:
dotnet user-secrets set "SeedUsers:AdminPassword" "<ADMIN_PASSWORD>" --project src/Registration.Api

dotnet user-secrets set "SeedUsers:StudentPassword" "<STUDENT_PASSWORD>" --project src/Registration.Api
Thay các giá trị mẫu bằng mật khẩu phù hợp.

Tài khoản quản trị mẫu: admin.

Tài khoản sinh viên mẫu: sv001, sv002 và các
tài khoản được tạo từ dữ liệu sinh viên.

Không lưu mật khẩu thật hoặc JWT Key lên GitHub.
Khởi tạo cơ sở dữ liệu
$env:ASPNETCORE_ENVIRONMENT="Development"

dotnet ef database update --project src/Registration.Api
Khởi tạo dữ liệu mẫu theo cơ chế seeding của dự án.

Tạo bảng AuditLogs:
Get-Content database/audit.sql -Raw |
docker exec -i course-registration-db psql -U registration_user -d registration_db
Build hệ thống
dotnet restore
dotnet build
Khởi động các ứng dụng
Mở các terminal riêng tại thư mục dự án.
Terminal 1 - Course Capacity Service
$env:ASPNETCORE_ENVIRONMENT="Development"

dotnet run --project src/CourseCapacity.Service --no-launch-profile --urls "http://localhost:8087"
Terminal 2 - Registration API
$env:ASPNETCORE_ENVIRONMENT="Development"

dotnet run --project src/Registration.Api --no-launch-profile --urls "http://localhost:8086"
Terminal 3 - Audit Worker
$env:DOTNET_ENVIRONMENT="Development"

dotnet run --project src/Audit.Worker
Terminal 4 - Notification Service
$env:ASPNETCORE_ENVIRONMENT="Development"

dotnet run --project src/Notification.Service --no-launch-profile --urls "http://localhost:8088"
Terminal 5 - Registration Web
dotnet run --project src/Registration.Web --no-launch-profile --urls "http://localhost:8089"
Truy cập hệ thống tại:

http://localhost:8089 13. Các cổng sử dụng
Thành phần Cổng
Registration API 8086
Course Capacity Service 8087
Notification Service 8088
Registration Web 8089
PostgreSQL 5434
RabbitMQ 5673
RabbitMQ Management 15673 14. Giao diện hệ thống
Giao diện được xây dựng bằng HTML, CSS và JavaScript,
sử dụng tông màu trắng và xanh dương.
Giao diện Admin

- Tổng quan thống kê.
- Quản lý học phần.
- Quản lý sinh viên.
- Danh sách đăng ký.
- Lịch sử Audit.
  Giao diện Student
- Tổng quan.
- Đăng ký học phần.
- Học phần của tôi.
- Thông báo.
- Thông tin cá nhân.
  Các thao tác thêm học phần, đăng ký và hủy đăng ký
  sử dụng biểu mẫu hoặc hộp thoại xác nhận phù hợp.

15. Kiểm thử hệ thống
    Các kịch bản kiểm thử:

- Đăng nhập đúng và sai thông tin.
- Kiểm tra quyền Admin và Student.
- Đăng ký học phần thành công.
- Từ chối đăng ký trùng.
- Từ chối đăng ký lớp hết chỗ.
- Hủy đăng ký và hoàn trả chỗ.
- Thay đổi sức chứa học phần.
- Khóa và mở khóa tài khoản.
- Ghi lịch sử Audit.
- Cập nhật số chỗ trên hai trình duyệt.
- Gửi thông báo riêng cho sinh viên.
- Tự động kết nối lại SignalR.
- Từ chối kết nối SignalR khi tài khoản bị khóa.
  Kiểm tra RabbitMQ:
  docker exec course-registration-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
  Kết quả kiểm thử tuần 6
  Kịch bản Kết quả
  Build Release và triển khai Docker Compose Thành công
  Triển khai với volume mới Thành công
  Health Check các dịch vụ có cấu hình kiểm tra Thành công
  Dừng và khởi động lại Audit Worker Sự kiện được lưu Audit và ACK
  Dừng và khởi động lại Notification Service Queue được xử lý sau khi phục hồi
  Đăng ký và hủy đăng ký bình thường Outbox được phát thành công
  RabbitMQ ngừng hoạt động Ba sự kiện thử nghiệm được lưu trong Outbox
  RabbitMQ phục hồi Ba sự kiện được phát lại; hai queue không còn message chờ hoặc chưa ACK
  Hai sinh viên đăng ký đồng thời học phần TEST001 có một chỗ HTTP 201 và HTTP 409
  Kiểm tra PostgreSQL sau đăng ký đồng thời Capacity = 1, RegisteredCount = 1, RemainingSeats = 0; một bản ghi Registered
  Trong thử nghiệm RabbitMQ, sự kiện đầu tiên được gửi thành công ở lần thử thứ 14; hai sự kiện tiếp theo được gửi ở lần thử đầu tiên. Audit Worker ghi lịch sử và ACK; Notification Service ghi log gửi SignalR và ACK.

16. Tiến độ phát triển
    Giai đoạn Nội dung Trạng thái
    Tuần 1 Khởi tạo hệ thống, cơ sở dữ liệu và REST API Hoàn thành
    Tuần 2 gRPC và xử lý đăng ký học phần Hoàn thành
    Tuần 3 RabbitMQ và Audit Worker Hoàn thành
    Tuần 4 Notification Service và SignalR Hoàn thành
    Tuần 5 JWT, phân quyền và giao diện quản lý Hoàn thành
    Tuần 6 Docker hóa, Health Check, Transactional Outbox và kiểm thử tích hợp Hoàn thành
    Tuần 7 Hoàn thiện báo cáo Kế hoạch
17. Hạn chế hiện tại

- Thông báo cá nhân được lưu trong sessionStorage.
- Chưa lưu thông báo cá nhân lâu dài trong cơ sở dữ liệu.
- Chưa hỗ trợ nhận lại thông báo bị bỏ lỡ khi ngoại tuyến.
- Kết nối SignalR đang hoạt động chưa bị thu hồi ngay
  khi tài khoản bị khóa.
- Thư viện SignalR phía trình duyệt được tải qua CDN.
- Transactional Outbox không bảo đảm phát sự kiện đúng một lần; consumer cần xử lý trùng lặp.
- Giao dịch gRPC về sức chứa và giao dịch đăng ký tại API vẫn tách biệt; cần xử lý thêm các tình huống lỗi phân tán không xác định.
- Cần tiếp tục kiểm thử chịu tải và các tình huống lỗi phức tạp.

18. Hướng phát triển tiếp theo

- Hoàn thiện báo cáo đồ án tuần 7.
- Hoàn thiện sơ đồ kiến trúc và mô tả luồng xử lý.
- Tổng hợp kết quả kiểm thử và minh chứng triển khai.
- Rà soát tài liệu hướng dẫn cài đặt, vận hành và các hạn chế của hệ thống.
