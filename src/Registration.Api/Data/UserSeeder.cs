using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Registration.Api.Models;

namespace Registration.Api.Data;

public static class UserSeeder
{
    public static async Task SeedAsync(
        RegistrationDbContext db,
        IConfiguration configuration)
    {
        var adminPassword =
            configuration["SeedUsers:AdminPassword"];

        var studentPassword =
            configuration["SeedUsers:StudentPassword"];

        if (string.IsNullOrWhiteSpace(adminPassword) ||
            string.IsNullOrWhiteSpace(studentPassword) ||
            adminPassword.Length < 12 ||
            studentPassword.Length < 12 ||
            adminPassword == studentPassword)
        {
            throw new InvalidOperationException(
                "Cau hinh mat khau khoi tao khong hop le");
        }

        var hasher = new PasswordHasher<User>();

        // Tao tai khoan Admin
        if (!await db.Users.AnyAsync(
            u => u.Username == "admin"))
        {
            var admin = new User
            {
                Username = "admin",
                Role = UserRoles.Admin,
                StudentId = null,
                IsActive = true
            };

            admin.PasswordHash =
                hasher.HashPassword(admin, adminPassword);

            db.Users.Add(admin);
        }

        // Lay danh sach sinh vien
        var students = await db.Students.ToListAsync();

        // Tao tai khoan cho tung sinh vien
        foreach (var student in students)
        {
            bool exists = await db.Users.AnyAsync(
                u => u.StudentId == student.Id);

            if (exists)
            {
                continue;
            }

            var user = new User
            {
                Username = student.StudentCode.ToLowerInvariant(),
                Role = UserRoles.Student,
                StudentId = student.Id,
                IsActive = true
            };

            user.PasswordHash =
                hasher.HashPassword(user, studentPassword);

            db.Users.Add(user);
        }

        await db.SaveChangesAsync();
    }
}