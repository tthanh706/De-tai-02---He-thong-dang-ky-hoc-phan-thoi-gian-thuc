# Đề tài 02 - Hệ thống đăng ký học phần thời gian thực

## 1. Giới thiệu

Hệ thống đăng ký học phần phân tán cho phép sinh viên
tra cứu, đăng ký và hủy đăng ký học phần.

Hệ thống sử dụng REST API để giao tiếp với client,
gRPC để giao tiếp giữa các service, RabbitMQ để phân phối
sự kiện và SignalR để cập nhật dữ liệu theo thời gian thực.

## 2. Công nghệ sử dụng

- C# và .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core
- PostgreSQL
- gRPC và Protocol Buffers
- RabbitMQ
- SignalR
- HTML, CSS, JavaScript
- Docker và Docker Compose
- Git và GitHub

## 3. Cấu trúc hệ thống

- Registration.Api: Xử lý REST API và đăng ký học phần.
- CourseCapacity.Service: Quản lý sức chứa qua gRPC.
- Notification.Service: Thông báo thời gian thực.
- Audit.Worker: Lưu lịch sử sự kiện.
- Registration.Web: Giao diện website.
- Registration.Contracts: Hợp đồng giao tiếp dùng chung.

## 4. Chức năng đã hoàn thành

- Khởi tạo Solution và 6 project.
- Khởi tạo PostgreSQL bằng Docker.
- Xây dựng Model, DbContext và Migration.
- Khởi tạo dữ liệu sinh viên và học phần mẫu.
- Tra cứu danh sách và chi tiết học phần.
- Giao tiếp giữa các service thông qua gRPC.
- Kiểm tra sức chứa lớp học phần.
- Đăng ký và hủy đăng ký học phần.
- Ngăn đăng ký trùng.
- Ngăn đăng ký vượt sức chứa.
- Trả lại chỗ khi hủy đăng ký.
- Ngăn hủy đăng ký nhiều lần.
- Tra cứu học phần đã đăng ký của sinh viên.
- Build Release thành công.

## 5. Kiến trúc hiện tại

Student Client
|
| REST API
v
Registration API
|
| gRPC
v
Course Capacity Service
|
v
PostgreSQL Database

Registration API và Course Capacity Service chạy
độc lập, sử dụng chung PostgreSQL.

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

## 8. Hướng dẫn cài đặt và chạy hệ thống

### Yêu cầu môi trường

- .NET SDK 10
- Docker Desktop
- Git
- Entity Framework Core CLI 10

Nếu chưa có EF Core CLI:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.0
```

### Khởi tạo PostgreSQL

Sao chép file .env.example thành .env và đặt mật khẩu.

```powershell
Copy-Item .env.example .env
docker compose up -d
docker compose ps
```

### Cấu hình kết nối cơ sở dữ liệu

Thay YOUR_PASSWORD bằng mật khẩu trong file .env.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/Registration.Api

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/CourseCapacity.Service
```

### Khởi tạo cơ sở dữ liệu

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project src/Registration.Api
```

### Thêm dữ liệu mẫu

```powershell
docker cp database/seed.sql course-registration-db:/tmp/seed.sql
docker exec course-registration-db psql -U registration_user -d registration_db -f /tmp/seed.sql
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

### Các cổng sử dụng

| Thành phần              | Cổng |
| ----------------------- | ---- |
| PostgreSQL              | 5434 |
| Registration API        | 8086 |
| Course Capacity Service | 8087 |

## 9. Kiểm thử hệ thống

Các trường hợp kiểm thử:

- Tra cứu danh sách học phần.
- Tra cứu chi tiết học phần.
- Kiểm tra sức chứa qua gRPC.
- Đăng ký học phần thành công.
- Từ chối đăng ký trùng.
- Từ chối đăng ký khi lớp hết chỗ.
- Đăng ký đồng thời không vượt sức chứa.
- Hủy đăng ký và trả lại số chỗ.
- Kiểm tra tính nhất quán của cơ sở dữ liệu.

## 10. Tiến độ phát triển

- Tuần 1: Khởi tạo hệ thống và cơ sở dữ liệu - Hoàn thành.
- Tuần 2: gRPC, đăng ký và hủy học phần - Hoàn thành phần lập trình.
- Tuần 3: RabbitMQ và Audit Worker.
- Tuần 4: SignalR và cập nhật thời gian thực.
- Tuần 5: Xây dựng Frontend.
- Tuần 6: Docker hóa, phục hồi sự cố và kiểm thử hệ thống.
- Tuần 7: Hoàn thiện báo cáo bài tập lớn.

## 11. Hướng phát triển tiếp theo

- Phát sự kiện đăng ký và hủy đăng ký qua RabbitMQ.
- Xây dựng Audit Worker.
- Cập nhật số chỗ theo thời gian thực bằng SignalR.
- Xây dựng giao diện website.
- Hoàn thiện cơ chế phục hồi khi giao tiếp giữa
  các service bị gián đoạn.
- Docker hóa toàn bộ hệ thống.
