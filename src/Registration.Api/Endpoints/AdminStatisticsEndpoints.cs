using Microsoft.EntityFrameworkCore;
using Registration.Api.Data;

namespace Registration.Api.Endpoints;

public static class AdminStatisticsEndpoints
{
    public static void MapAdminStatisticsEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/admin/statistics")
            .RequireAuthorization("AdminOnly");

        // Thong ke tong quan he thong
        group.MapGet("", async (
            RegistrationDbContext db) =>
        {
            var totalStudents =
                await db.Students.CountAsync();

            var totalCourses =
                await db.Courses.CountAsync();

            var totalRegistrations =
                await db.Registrations.CountAsync();

            var activeRegistrations =
                await db.Registrations.CountAsync(
                    r => r.Status == "Registered");

            var cancelledRegistrations =
                await db.Registrations.CountAsync(
                    r => r.Status == "Cancelled");

            var activeAccounts =
                await db.Users.CountAsync(
                    u => u.IsActive);

            var lockedAccounts =
                await db.Users.CountAsync(
                    u => !u.IsActive);

            var totalCapacity =
                await db.Courses.SumAsync(
                    c => c.Capacity);

            var totalRegisteredSeats =
                await db.Courses.SumAsync(
                    c => c.RegisteredCount);

            var fullCourses =
                await db.Courses.CountAsync(
                    c => c.RegisteredCount >= c.Capacity);

            return Results.Ok(new
            {
                totalStudents,
                totalCourses,
                totalRegistrations,
                activeRegistrations,
                cancelledRegistrations,
                activeAccounts,
                lockedAccounts,
                totalCapacity,
                totalRegisteredSeats,

                remainingSeats =
                    totalCapacity - totalRegisteredSeats,

                fullCourses
            });
        });

        // Thong ke suc chua tung hoc phan
        group.MapGet("/courses", async (
            RegistrationDbContext db) =>
        {
            var courses = await db.Courses
                .AsNoTracking()
                .OrderByDescending(c => c.RegisteredCount)
                .Select(c => new
                {
                    c.Id,
                    c.CourseCode,
                    c.CourseName,
                    c.Capacity,
                    c.RegisteredCount,

                    RemainingSeats =
                        c.Capacity - c.RegisteredCount,

                    OccupancyRate = c.Capacity > 0
                        ? Math.Round(
                            (double)c.RegisteredCount
                            / c.Capacity * 100, 2)
                        : 0,

                    IsFull =
                        c.RegisteredCount >= c.Capacity
                })
                .ToListAsync();

            return Results.Ok(courses);
        });
    }
}