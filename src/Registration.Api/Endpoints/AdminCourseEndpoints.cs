using Grpc.Core;
using Registration.Contracts.Grpc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registration.Api.Data;
using Registration.Api.Models;
using Registration.Contracts.DTOs;

namespace Registration.Api.Endpoints;

public static class AdminCourseEndpoints
{
    public static void MapAdminCourseEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/admin/courses")
            .RequireAuthorization("AdminOnly");

        // Xem danh sach hoc phan
        group.MapGet("", async (
            RegistrationDbContext db) =>
        {
            var courses = await db.Courses
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .ToListAsync();

            return Results.Ok(courses);
        });

        // Them hoc phan moi
        group.MapPost("", async (
            CreateCourseRequest request,
            RegistrationDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.CourseCode) ||
                string.IsNullOrWhiteSpace(request.CourseName) ||
                string.IsNullOrWhiteSpace(request.Lecturer) ||
                request.Credits <= 0 ||
                request.Capacity <= 0)
            {
                return Results.BadRequest(new
                {
                    message = "Thong tin hoc phan khong hop le"
                });
            }

            var courseCode = request.CourseCode
                .Trim().ToUpperInvariant();

            var exists = await db.Courses
                .AnyAsync(c => c.CourseCode == courseCode);

            if (exists)
            {
                return Results.Conflict(new
                {
                    message = "Ma hoc phan da ton tai"
                });
            }

            var course = new Course
            {
                CourseCode = courseCode,
                CourseName = request.CourseName.Trim(),
                Lecturer = request.Lecturer.Trim(),
                Credits = request.Credits,
                Capacity = request.Capacity,
                RegisteredCount = 0
            };

            db.Courses.Add(course);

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
                    message = "Ma hoc phan da ton tai"
                });
            }

            return Results.Created(
                $"/courses/{course.Id}", course);
        });

        // Cap nhat thong tin hoc phan
        group.MapPut("/{id:int}", async (
            int id,
            UpdateCourseRequest request,
            RegistrationDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.CourseName) ||
                string.IsNullOrWhiteSpace(request.Lecturer) ||
                request.Credits <= 0)
            {
                return Results.BadRequest(new
                {
                    message = "Thong tin hoc phan khong hop le"
                });
            }

            var course = await db.Courses.FindAsync(id);

            if (course == null)
            {
                return Results.NotFound(new
                {
                    message = "Khong tim thay hoc phan"
                });
            }

            course.CourseName = request.CourseName.Trim();
            course.Lecturer = request.Lecturer.Trim();
            course.Credits = request.Credits;

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = "Cap nhat hoc phan thanh cong",
                course
            });
        });

        // Cap nhat suc chua qua gRPC
group.MapPut("/{id:int}/capacity", async (
    int id,
    UpdateCourseCapacityRequest request,
    CourseCapacity.CourseCapacityClient client,
    ILogger<Program> logger) =>
{
    if (id <= 0 || request.Capacity <= 0)
    {
        return Results.BadRequest(new
        {
            message = "Suc chua khong hop le"
        });
    }

    try
    {
        var result = await client.UpdateCapacityAsync(
            new UpdateCapacityRequest
            {
                CourseId = id,
                NewCapacity = request.Capacity
            },
            deadline: DateTime.UtcNow.AddSeconds(15));

        return Results.Ok(new
        {
            message = result.Message,
            courseId = result.CourseId,
            capacity = result.Capacity,
            registeredCount = result.RegisteredCount,
            remainingSeats = result.RemainingSeats
        });
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.NotFound)
    {
        return Results.NotFound(new
        {
            message = ex.Status.Detail
        });
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.FailedPrecondition)
    {
        return Results.Conflict(new
        {
            message = ex.Status.Detail
        });
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.InvalidArgument)
    {
        return Results.BadRequest(new
        {
            message = ex.Status.Detail
        });
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.Unavailable ||
              ex.StatusCode == StatusCode.DeadlineExceeded)
    {
        logger.LogError(
            ex,
            "Cannot confirm capacity update for course {CourseId}",
            id);

        return Results.Json(new
        {
            message = "Khong the xac nhan ket qua cap nhat. Hay tai lai thong tin hoc phan."
        }, statusCode: 503);
    }
    });
    }
}