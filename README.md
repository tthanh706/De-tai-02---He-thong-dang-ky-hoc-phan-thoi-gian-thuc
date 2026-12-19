# Đề tài 02 - Hệ thống đăng ký học phần thời gian thực

## 1. Giới thiệu

Hệ thống đăng ký học phần phân tán cho phép sinh viên
tra cứu, đăng ký và hủy đăng ký học phần.

Hệ thống sử dụng REST API để giao tiếp với client,
gRPC để giao tiếp giữa các service, RabbitMQ để phân phối
sự kiện và Audit Worker để lưu lịch sử thay đổi.

SignalR được sử dụng để cập nhật số chỗ còn lại theo thời gian thực.

## 2. Công nghệ sử dụng

- C# và .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core
- PostgreSQL
- gRPC và Protocol Buffers
- RabbitMQ và RabbitMQ.Client
- Worker Service
- SignalR
- HTML, CSS, JavaScript
- Docker và Docker Compose
- Git và GitHub

## 3. Cấu trúc hệ thống

- Registration.Api: Xử lý REST API, đăng ký, hủy đăng ký
  và phát sự kiện RabbitMQ.
- CourseCapacity.Service: Quản lý sức chứa qua gRPC.
- Audit.Worker: Nhận sự kiện và lưu lịch sử đăng ký.
- Registration.Contracts: Chứa DTO, hợp đồng gRPC,
  hợp đồng sự kiện và cấu hình topology RabbitMQ.
- Notification.Service: Nhận sự kiện RabbitMQ và gửi thông báo thời gian thực qua SignalR.
- Registration.Web: Giao diện kiểm thử SignalR, chuẩn bị phát triển giao diện chính thức.

## 4. Kiến trúc hệ thống hiện tại

```mermaid
flowchart TD
    A[Student Client] -->|REST API| B[Registration API]
    B -->|gRPC| C[Course Capacity Service]
    B --> D[(PostgreSQL)]
    C --> D
    B -->|Publish Event| E[RabbitMQ Topic Exchange]
    E --> F[Audit Queue]
    E --> G[Notification Queue]
    F --> H[Audit Worker]
    H --> D
    G --> I[Notification Service]
    I -->|SignalR| A
```

## 5. Chức năng đã hoàn thành

### Khởi tạo hệ thống

- Khởi tạo Solution và 6 project.
- Thiết lập Project Reference.
- Khởi tạo PostgreSQL bằng Docker.
- Xây dựng Model, DbContext và Migration.
- Khởi tạo dữ liệu sinh viên và học phần mẫu.

### Đăng ký học phần

- Tra cứu danh sách và chi tiết học phần.
- Kiểm tra sức chứa thông qua gRPC.
- Đăng ký và hủy đăng ký học phần.
- Ngăn đăng ký trùng.
- Ngăn đăng ký vượt sức chứa.
- Trả lại chỗ khi hủy đăng ký.
- Ngăn hủy đăng ký nhiều lần.
- Tra cứu học phần đã đăng ký của sinh viên.

### Xử lý bất đồng bộ

- Khởi tạo RabbitMQ bằng Docker Compose.
- Xây dựng Event Publisher.
- Khai báo Topic Exchange và hai Queue độc lập.
- Phát sự kiện RegistrationCreated.
- Phát sự kiện RegistrationCancelled.
- Phân phối cùng sự kiện đến nhiều Queue.
- Xây dựng Audit Worker.
- Giải mã và kiểm tra thông điệp JSON.
- Lưu lịch sử sự kiện vào bảng AuditLogs.
- Xác nhận thông điệp bằng ACK/NACK.
- Ngăn lưu trùng sự kiện theo EventId.
- Tiếp tục xử lý thông điệp sau khi Worker
  được khởi động lại.

## 6. REST API

| Method | Endpoint                            | Chức năng                  |
| ------ | ----------------------------------- | -------------------------- |
| GET    | /                                   | Kiểm tra API               |
| GET    | /courses                            | Danh sách học phần         |
| GET    | /courses/{id}                       | Chi tiết học phần          |
| GET    | /courses/{id}/capacity              | Kiểm tra sức chứa qua gRPC |
| POST   | /registrations                      | Đăng ký học phần           |
| DELETE | /registrations/{id}                 | Hủy đăng ký                |
| GET    | /students/{studentId}/registrations | Học phần đã đăng ký        |

## 7. Các phương thức gRPC

- CheckCapacity: Kiểm tra số chỗ còn lại.
- ReserveSeat: Giữ một chỗ đăng ký.
- ReleaseSeat: Trả lại một chỗ.

Hợp đồng gRPC được định nghĩa tại:

src/Registration.Contracts/Protos/capacity.proto

## 8. Cấu hình RabbitMQ

### Exchange

- Name: registration.events
- Type: topic
- Durable: true

### Queue

- registration.audit.queue
- registration.notification.queue

### Routing Key

- registration.created
- registration.cancelled

### Binding Key

- registration.\*

Registration API đóng vai trò Producer.

RabbitMQ định tuyến thông điệp từ Exchange
đến hai Queue độc lập.

Audit Worker đóng vai trò Consumer, nhận thông điệp
từ registration.audit.queue, lưu dữ liệu vào PostgreSQL
và gửi ACK sau khi xử lý thành công.

Notification Service nhận thông điệp từ registration.notification.queue, gửi thông báo qua SignalR và ACK sau khi xử lý thành công.

## 9. Cơ sở dữ liệu

Các bảng dữ liệu chính:

- Students: Thông tin sinh viên.
- Courses: Thông tin lớp học phần và sức chứa.
- Registrations: Thông tin đăng ký học phần.
- AuditLogs: Lịch sử sự kiện đăng ký và hủy đăng ký.

Bảng AuditLogs sử dụng ràng buộc UNIQUE trên EventId
để tránh lưu trùng sự kiện.

## 10. Hướng dẫn cài đặt và chạy hệ thống

### Yêu cầu môi trường

- .NET SDK 10
- Docker Desktop
- Git
- Entity Framework Core CLI 10

Nếu chưa có EF Core CLI:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.0
```

### Khởi tạo PostgreSQL và RabbitMQ

Nếu chưa có file .env, sao chép từ file mẫu:

```powershell
Copy-Item .env.example .env
```

Cập nhật mật khẩu trong file .env.

Khởi chạy các container:

```powershell
docker compose up -d
docker compose ps
```

Đảm bảo PostgreSQL và RabbitMQ đã hoạt động.

### Cấu hình kết nối PostgreSQL

Thay YOUR_PASSWORD bằng mật khẩu PostgreSQL
được thiết lập trong file .env.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/Registration.Api

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/CourseCapacity.Service

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/Audit.Worker
```

### Cấu hình RabbitMQ

Thay YOUR_RABBITMQ_PASSWORD bằng mật khẩu RabbitMQ
được thiết lập trong file .env.

```powershell
dotnet user-secrets set "RabbitMQ:Password" "YOUR_RABBITMQ_PASSWORD" --project src/Registration.Api

dotnet user-secrets set "RabbitMQ:Password" "YOUR_RABBITMQ_PASSWORD" --project src/Audit.Worker
```

### Khởi tạo cơ sở dữ liệu

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet ef database update --project src/Registration.Api
```

### Thêm dữ liệu mẫu

```powershell
docker cp database/seed.sql course-registration-db:/tmp/seed.sql

docker exec course-registration-db psql -U registration_user -d registration_db -v ON_ERROR_STOP=1 -f /tmp/seed.sql
```

### Tạo bảng AuditLogs

```powershell
docker cp database/audit.sql course-registration-db:/tmp/audit.sql

docker exec course-registration-db psql -U registration_user -d registration_db -v ON_ERROR_STOP=1 -f /tmp/audit.sql
```

### Build hệ thống

```powershell
dotnet build
```

### Terminal 1 - Course Capacity Service

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run --project src/CourseCapacity.Service --no-build --no-launch-profile --urls "http://localhost:8087"
```

### Terminal 2 - Registration API

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run --project src/Registration.Api --no-build --no-launch-profile --urls "http://localhost:8086"
```

### Terminal 3 - Audit Worker

```powershell
$env:DOTNET_ENVIRONMENT = "Development"

dotnet run --project src/Audit.Worker --no-build --no-launch-profile
```

### Các cổng sử dụng

| Thành phần              | Cổng  |
| ----------------------- | ----- |
| PostgreSQL              | 5434  |
| Registration API        | 8086  |
| Course Capacity Service | 8087  |
| RabbitMQ AMQP           | 5673  |
| RabbitMQ Management     | 15673 |

RabbitMQ Management:

http://localhost:15673

## 11. Kết quả kiểm thử

- Tra cứu danh sách và chi tiết học phần.
- Giao tiếp gRPC giữa các service.
- Đăng ký học phần thành công.
- Từ chối đăng ký trùng.
- Từ chối đăng ký khi lớp hết chỗ.
- Đăng ký đồng thời không vượt sức chứa.
- Hủy đăng ký và trả lại số chỗ.
- Phát sự kiện đăng ký và hủy đăng ký.
- Phân phối sự kiện đến hai Queue độc lập.
- Audit Worker nhận và lưu lịch sử sự kiện.
- Kiểm tra dữ liệu AuditLogs không có EventId trùng.
- Build Release thành công.

## 12. Tiến độ phát triển

- Tuần 1: Khởi tạo hệ thống và cơ sở dữ liệu - Hoàn thành.
- Tuần 2: gRPC, đăng ký và hủy học phần - Hoàn thành.
- Tuần 3: RabbitMQ và Audit Worker - Hoàn thành.
- Tuần 4: SignalR và cập nhật thời gian thực - Hoàn thành.
- Tuần 5: Xây dựng Frontend.
- Tuần 6: Docker hóa, phục hồi sự cố và kiểm thử hệ thống.
- Tuần 7: Hoàn thiện báo cáo bài tập lớn.

## 13. Hướng phát triển tiếp theo

- Xây dựng giao diện website đăng ký học phần.
- Hoàn thiện cơ chế phục hồi sự cố giữa các service.
- Bổ sung Outbox để hạn chế mất sự kiện khi phát thất bại.
- Hoàn thiện Dockerfile và Docker Compose
  cho toàn bộ hệ thống.

## 14. Thông báo thời gian thực bằng SignalR

### Notification Service

Notification Service nhận sự kiện từ RabbitMQ
và gửi thông báo đến các client thông qua SignalR.

- Nhận sự kiện RegistrationCreated.
- Nhận sự kiện RegistrationCancelled.
- Phân phối thông báo theo nhóm học phần.
- Cập nhật số chỗ còn lại mà không cần tải lại trang.
- Sử dụng ACK/NACK khi xử lý thông điệp.
- Tự động thử kết nối lại RabbitMQ khi xảy ra sự cố.
- Hỗ trợ tự động phục hồi kết nối SignalR.

### SignalR Hub

Endpoint:

http://localhost:8088/hubs/courses

Các phương thức:

| Phương thức   | Chức năng                       |
| ------------- | ------------------------------- |
| JoinCourse    | Tham gia nhóm theo dõi học phần |
| LeaveCourse   | Rời nhóm theo dõi học phần      |
| CourseUpdated | Sự kiện server gửi đến client   |

Tên nhóm được xác định theo CourseId:

- course-1
- course-2
- course-3

### Luồng xử lý thông báo

```mermaid
flowchart TD
    A[Registration API] --> B[RabbitMQ Topic Exchange]
    B --> C[Audit Queue]
    B --> D[Notification Queue]
    C --> E[Audit Worker]
    E --> F[(PostgreSQL)]
    D --> G[Notification Consumer]
    G --> H[SignalR Hub]
    H --> I[Client A]
    H --> J[Client B]
```

### Cấu hình mật khẩu RabbitMQ

```powershell
dotnet user-secrets set "RabbitMQ:Password" "YOUR_RABBITMQ_PASSWORD" --project src/Notification.Service
```

### Terminal 4 - Notification Service

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run --project src/Notification.Service --no-build --no-launch-profile --urls "http://localhost:8088"
```

### Terminal 5 - Registration Web

```powershell
dotnet run --project src/Registration.Web --no-build --no-launch-profile --urls "http://localhost:8089"
```

### Các cổng bổ sung

| Thành phần           | Cổng |
| -------------------- | ---- |
| Notification Service | 8088 |
| Registration Web     | 8089 |

### Giao diện kiểm thử

http://localhost:8089/signalr-test.html

Giao diện sử dụng HTML, CSS, JavaScript
và thư viện SignalR Client.

Thư viện SignalR Client được tải từ CDN,
do đó trình duyệt cần kết nối Internet.

### Kết quả kiểm thử

| Nội dung                             | Kết quả    |
| ------------------------------------ | ---------- |
| Kết nối SignalR                      | Thành công |
| Tham gia nhóm học phần               | Thành công |
| Nhận sự kiện đăng ký                 | Thành công |
| Nhận sự kiện hủy đăng ký             | Thành công |
| Cập nhật số chỗ từ 40 xuống 39       | Thành công |
| Cập nhật số chỗ từ 39 lên 40 qua API | Thành công |
| Phân phối thông báo theo nhóm        | Thành công |
| Tự động phục hồi kết nối SignalR     | Thành công |
| Tự động tham gia lại nhóm            | Thành công |
| Nhận thông báo sau khi phục hồi      | Thành công |
| Build Release toàn bộ 6 project      | Thành công |

### Kiểm thử phục hồi kết nối

Khi Notification Service ngừng hoạt động,
client phát hiện mất kết nối và tự động thử
kết nối lại sau mỗi 5 giây.

Sau khi service hoạt động trở lại,
client tự động tham gia lại nhóm học phần
và tiếp tục nhận thông báo mới.

Trong lần kiểm thử, thời gian từ lúc phát hiện
mất kết nối đến lúc tham gia lại nhóm là 11 giây.

### Hạn chế hiện tại

- Giao diện hiện tại phục vụ kiểm thử SignalR.
- Chưa đồng bộ lại dữ liệu bị bỏ lỡ khi mất kết nối.
- SignalR không bảo đảm lưu trữ thông báo cho client offline.
- Chưa triển khai Outbox để bảo đảm phát sự kiện.
- Chưa Docker hóa toàn bộ các service.

Các nội dung trên sẽ tiếp tục được hoàn thiện
trong những giai đoạn phát triển tiếp theo.
