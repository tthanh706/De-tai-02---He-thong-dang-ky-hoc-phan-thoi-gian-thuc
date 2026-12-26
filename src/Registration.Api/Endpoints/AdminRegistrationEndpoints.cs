using Microsoft.EntityFrameworkCore;
using Registration.Api.Data;

namespace Registration.Api.Endpoints;

public static class AdminRegistrationEndpoints
{
    public static void MapAdminRegistrationEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/admin/registrations")
            .RequireAuthorization("AdminOnly");

        // Xem va loc danh sach dang ky
        group.MapGet("", async (
            int? studentId,
            int? courseId,
            string? status,
            RegistrationDbContext db) =>
        {
            var query = db.Registrations
                .AsNoTracking()
                .AsQueryable();

            // Loc theo sinh vien
            if (studentId.HasValue)
            {
                query = query.Where(
                    r => r.StudentId == studentId.Value);
            }

            // Loc theo hoc phan
            if (courseId.HasValue)
            {
                query = query.Where(
                    r => r.CourseId == courseId.Value);
            }

            // Loc theo trang thai
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status != "Registered" &&
                    status != "Cancelled")
                {
                    return Results.BadRequest(new
                    {
                        message = "Trang thai khong hop le"
                    });
                }

                query = query.Where(
                    r => r.Status == status);
            }

            var registrations = await (
                from r in query
                join s in db.Students
                    on r.StudentId equals s.Id
                join c in db.Courses
                    on r.CourseId equals c.Id
                orderby r.Id descending
                select new
                {
                    RegistrationId = r.Id,
                    r.StudentId,
                    s.StudentCode,
                    s.FullName,
                    s.ClassName,
                    r.CourseId,
                    c.CourseCode,
                    c.CourseName,
                    c.Credits,
                    r.Status,
                    r.CreatedAt
                })
                .ToListAsync();

            return Results.Ok(registrations);
        });
    }
}