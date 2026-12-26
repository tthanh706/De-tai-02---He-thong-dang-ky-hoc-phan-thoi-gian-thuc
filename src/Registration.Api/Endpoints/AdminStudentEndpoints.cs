using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registration.Api.Data;
using Registration.Api.Models;
using Registration.Contracts.DTOs;

namespace Registration.Api.Endpoints;

public static class AdminStudentEndpoints
{
    public static void MapAdminStudentEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/admin/students")
            .RequireAuthorization("AdminOnly");

        // 1. Xem danh sach sinh vien
        group.MapGet("", async (
            RegistrationDbContext db) =>
        {
            var students = await (
                from s in db.Students
                join u in db.Users
                    on (int?)s.Id equals u.StudentId
                    into accounts
                from u in accounts.DefaultIfEmpty()
                orderby s.Id
                select new
                {
                    s.Id,
                    s.StudentCode,
                    s.FullName,
                    s.ClassName,
                    Username = u == null ? null : u.Username,
                    IsActive = u == null
                        ? (bool?)null
                        : u.IsActive
                })
                .ToListAsync();

            return Results.Ok(students);
        });

        // 2. Them sinh vien va tao tai khoan
        group.MapPost("", async (
            CreateStudentRequest request,
            RegistrationDbContext db,
            IPasswordHasher<User> passwordHasher) =>
        {
            if (string.IsNullOrWhiteSpace(request.StudentCode) ||
                string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.ClassName) ||
                string.IsNullOrWhiteSpace(request.Password) ||
                request.Password.Length < 12 ||
                request.Password.Length > 128)
            {
                return Results.BadRequest(new
                {
                    message = "Thong tin sinh vien khong hop le. Mat khau phai tu 12 den 128 ky tu"
                });
            }

            var studentCode = request.StudentCode
                .Trim().ToUpperInvariant();

            if (studentCode.Length > 50)
            {
                return Results.BadRequest(new
                {
                    message = "Ma sinh vien qua dai"
                });
            }

            var username = studentCode.ToLowerInvariant();

            var exists = await db.Students.AnyAsync(
                s => s.StudentCode == studentCode);

            var userExists = await db.Users.AnyAsync(
                u => u.Username == username);

            if (exists || userExists)
            {
                return Results.Conflict(new
                {
                    message = "Ma sinh vien hoac tai khoan da ton tai"
                });
            }

            var student = new Student
            {
                StudentCode = studentCode,
                FullName = request.FullName.Trim(),
                ClassName = request.ClassName.Trim()
            };

            var user = new User
            {
                Username = username,
                Role = UserRoles.Student,
                Student = student,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash = passwordHasher
                .HashPassword(user, request.Password);

            db.Users.Add(user);

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return Results.Conflict(new
                {
                    message = "Ma sinh vien hoac tai khoan da ton tai"
                });
            }

            return Results.Json(new
            {
                message = "Them sinh vien thanh cong",
                student.Id,
                student.StudentCode,
                student.FullName,
                student.ClassName,
                user.Username,
                user.Role,
                user.IsActive
            }, statusCode: 201);
        });

        // 3. Cap nhat thong tin sinh vien
        group.MapPut("/{id:int}", async (
            int id,
            UpdateStudentRequest request,
            RegistrationDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.ClassName))
            {
                return Results.BadRequest(new
                {
                    message = "Thong tin sinh vien khong hop le"
                });
            }

            var student = await db.Students.FindAsync(id);

            if (student == null)
            {
                return Results.NotFound(new
                {
                    message = "Khong tim thay sinh vien"
                });
            }

            student.FullName = request.FullName.Trim();
            student.ClassName = request.ClassName.Trim();

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = "Cap nhat sinh vien thanh cong",
                student
            });
        });

        // 4. Khoa hoac mo khoa tai khoan
        group.MapPut("/{id:int}/status", async (
            int id,
            UpdateStudentStatusRequest request,
            RegistrationDbContext db) =>
        {
            if (!request.IsActive.HasValue)
            {
                return Results.BadRequest(new
                {
                    message = "Trang thai khong hop le"
                });
            }

            var user = await db.Users.FirstOrDefaultAsync(
                u => u.StudentId == id &&
                     u.Role == UserRoles.Student);

            if (user == null)
            {
                return Results.NotFound(new
                {
                    message = "Khong tim thay tai khoan sinh vien"
                });
            }

            user.IsActive = request.IsActive.Value;

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = user.IsActive
                    ? "Mo khoa tai khoan thanh cong"
                    : "Khoa tai khoan thanh cong",

                user.StudentId,
                user.Username,
                user.IsActive
            });
        });
    }
}