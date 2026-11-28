# Đề tài 02 - Hệ thống đăng ký học phần thời gian thực

## 1. Giới thiệu

Hệ thống đăng ký học phần phân tán cho phép sinh viên
tra cứu, đăng ký và hủy đăng ký học phần, đồng thời
cập nhật số chỗ còn lại theo thời gian thực.

## 2. Công nghệ sử dụng

- C# và .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core
- PostgreSQL
- gRPC
- RabbitMQ
- SignalR
- HTML, CSS, JavaScript
- Docker và Docker Compose
- Git và GitHub

## 3. Cấu trúc hệ thống

- Registration.Api
- CourseCapacity.Service
- Notification.Service
- Audit.Worker
- Registration.Web
- Registration.Contracts

## 4. Tiến độ tuần 1

- Khởi tạo Solution và 6 project.
- Thiết lập Project Reference.
- Khởi tạo PostgreSQL bằng Docker.
- Xây dựng Model và DbContext.
- Tạo Migration và cơ sở dữ liệu.
- Thêm dữ liệu mẫu.
- Xây dựng REST API tra cứu học phần.
- Kiểm thử API và build Release thành công.

## 5. Hướng dẫn chạy hệ thống tuần 1

### Khởi tạo cơ sở dữ liệu

Sao chép file .env.example thành .env và đặt mật khẩu.

```powershell
Copy-Item .env.example .env
docker compose up -d
```

### Cấu hình kết nối

Thay YOUR_PASSWORD bằng mật khẩu trong file .env.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=registration_db;Username=registration_user;Password=YOUR_PASSWORD" --project src/Registration.Api
```

### Tạo cơ sở dữ liệu

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project src/Registration.Api
```

### Thêm dữ liệu mẫu

```powershell
docker cp database/seed.sql course-registration-db:/tmp/seed.sql
docker exec course-registration-db psql -U registration_user -d registration_db -f /tmp/seed.sql
```

### Khởi chạy API

```powershell
dotnet run --project src/Registration.Api --no-launch-profile --urls "http://localhost:8086"
```

## 6. API đã hoàn thành

| Method | Endpoint      | Chức năng          |
| ------ | ------------- | ------------------ |
| GET    | /             | Kiểm tra API       |
| GET    | /courses      | Danh sách học phần |
| GET    | /courses/{id} | Chi tiết học phần  |

## 7. Kế hoạch phát triển

- Tuần 1: Khởi tạo hệ thống và cơ sở dữ liệu.
- Tuần 2: gRPC và chức năng đăng ký, hủy đăng ký.
- Tuần 3: RabbitMQ và Audit Worker.
- Tuần 4: SignalR và cập nhật thời gian thực.
- Tuần 5: Xây dựng Frontend.
- Tuần 6: Docker hóa và kiểm thử toàn bộ hệ thống.
- Tuần 7: Hoàn thiện báo cáo bài tập lớn.
