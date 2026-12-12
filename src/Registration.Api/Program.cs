using Registration.Api.Messaging;
using Registration.Contracts.Events;
using Registration.Contracts.DTOs;
using Registration.Api.Models;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Registration.Api.Data;
using Registration.Contracts.Grpc;
using Grpc.Core;

var builder = WebApplication.CreateBuilder(args);

// Ket noi PostgreSQL
builder.Services.AddDbContext<RegistrationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

// Dang ky gRPC Client
builder.Services.AddGrpcClient<CourseCapacity.CourseCapacityClient>(
    options =>
    {
        options.Address = new Uri(
            builder.Configuration["GrpcServices:CourseCapacity"]!);
    });

// Dang ky RabbitMQ Event Publisher
builder.Services.AddSingleton<RabbitMqEventPublisher>();

builder.Services.AddSingleton<IEventPublisher>(services =>
    services.GetRequiredService<RabbitMqEventPublisher>());

var app = builder.Build();

// Khoi tao RabbitMQ Exchange va Queue
try
{
    var publisher = app.Services
        .GetRequiredService<RabbitMqEventPublisher>();

    using var timeout =
        new CancellationTokenSource(TimeSpan.FromSeconds(15));

    await publisher.InitializeAsync(timeout.Token);
}
catch (Exception ex)
{
    app.Logger.LogError(
        ex, "Khong the khoi tao RabbitMQ");
}

// Kiem tra API
app.MapGet("/", () => "Registration API is running");

// Lay danh sach lop hoc phan
app.MapGet("/courses", async (RegistrationDbContext db) =>
{
    var courses = await db.Courses
        .AsNoTracking()
        .OrderBy(c => c.Id)
        .ToListAsync();

    return Results.Ok(courses);
});

// Lay chi tiet lop hoc phan
app.MapGet("/courses/{id:int}", async (
    int id, RegistrationDbContext db) =>
{
    var course = await db.Courses
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.Id == id);

    if (course == null)
    {
        return Results.NotFound(new
        {
            message = "Khoomg tìm thấy lớp học phần"
        });
    }

    return Results.Ok(course);
});

// Kiem tra suc chua qua gRPC
app.MapGet("/courses/{id:int}/capacity", async (
    int id,
    CourseCapacity.CourseCapacityClient client) =>
{
    try
    {
        var response = await client.CheckCapacityAsync(
            new CapacityRequest
            {
                CourseId = id
            },
            deadline: DateTime.UtcNow.AddSeconds(30));

        return Results.Ok(new
        {
            response.Success,
            response.Message,
            response.CourseId,
            response.Capacity,
            response.RegisteredCount,
            response.RemainingSeats
        });
    }
    catch (RpcException ex)
    {
        Console.WriteLine(ex.ToString());

        return Results.Json(new
        {
            message = "Khong the ket noi Course Capacity Service",
            status = ex.StatusCode.ToString(),
            detail = ex.Status.Detail
        }, statusCode: 503);
    }
});

// Dang ky hoc phan
app.MapPost("/registrations", async (
    CreateRegistrationRequest request,
    RegistrationDbContext db,
    CourseCapacity.CourseCapacityClient client,
    IEventPublisher publisher,
    ILogger<Program> logger) =>
{
    // Kiem tra du lieu dau vao
    if (request.StudentId <= 0 || request.CourseId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "StudentId va CourseId khong hop le"
        });
    }

    // Kiem tra sinh vien
    var studentExists = await db.Students
        .AnyAsync(s => s.Id == request.StudentId);

    if (!studentExists)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay sinh vien"
        });
    }

    // Kiem tra hoc phan
    var courseExists = await db.Courses
        .AnyAsync(c => c.Id == request.CourseId);

    if (!courseExists)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay hoc phan"
        });
    }

    // Kiem tra dang ky trung
    var alreadyRegistered = await db.Registrations
        .AnyAsync(r =>
            r.StudentId == request.StudentId &&
            r.CourseId == request.CourseId &&
            r.Status == "Registered");

    if (alreadyRegistered)
    {
        return Results.Conflict(new
        {
            message = "Sinh vien da dang ky hoc phan nay"
        });
    }

    CapacityResponse reserve;

    try
    {
        // Kiem tra suc chua qua gRPC
        var capacity = await client.CheckCapacityAsync(
            new CapacityRequest
            {
                CourseId = request.CourseId
            },
            deadline: DateTime.UtcNow.AddSeconds(30));

        if (!capacity.Success)
        {
            return Results.Conflict(new
            {
                message = capacity.Message
            });
        }

        // Giu cho qua gRPC
        reserve = await client.ReserveSeatAsync(
            new CapacityRequest
            {
                CourseId = request.CourseId
            },
            deadline: DateTime.UtcNow.AddSeconds(30));

        if (!reserve.Success)
        {
            return Results.Conflict(new
            {
                message = reserve.Message
            });
        }
    }
    catch (RpcException ex)
    {
        logger.LogError(ex, "Loi giao tiep gRPC");

        return Results.Json(new
        {
            message = "Khong the xac nhan ket qua giu cho"
        }, statusCode: 503);
    }

    // Tao ban ghi dang ky
    var registration =
        new global::Registration.Api.Models.Registration
    {
        StudentId = request.StudentId,
        CourseId = request.CourseId,
        Status = "Registered",
        CreatedAt = DateTime.UtcNow
    };

    db.Registrations.Add(registration);

    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex)
        when (ex.InnerException is PostgresException pg)
    {
        // PostgreSQL tu choi luu: hoan tra cho
        try
        {
            var released = await client.ReleaseSeatAsync(
                new CapacityRequest
                {
                    CourseId = request.CourseId
                },
                deadline: DateTime.UtcNow.AddSeconds(30));

            if (!released.Success)
            {
                logger.LogError(
                    "Khong the hoan tra cho hoc phan {CourseId}",
                    request.CourseId);

                return Results.Json(new
                {
                    message = "Can kiem tra lai suc chua"
                }, statusCode: 503);
            }
        }
        catch (RpcException releaseError)
        {
            logger.LogError(
                releaseError,
                "Loi hoan tra cho");

            return Results.Json(new
            {
                message = "Can kiem tra lai suc chua"
            }, statusCode: 503);
        }

        if (pg.SqlState == "23505")
        {
            return Results.Conflict(new
            {
                message = "Sinh vien da dang ky hoc phan nay"
            });
        }

        logger.LogError(ex, "Loi luu dang ky");

        return Results.Problem("Khong the luu dang ky");
    }
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Chua xac dinh duoc ket qua luu dang ky");

        return Results.Json(new
        {
            message = "Can kiem tra lai trang thai dang ky"
        }, statusCode: 503);
    }

    logger.LogInformation(
        "Student {StudentId} registered course {CourseId}",
        request.StudentId,
        request.CourseId);
        // Tao su kien dang ky hoc phan
var registrationEvent = new RegistrationEvent
{
    EventType = RegistrationEventTypes.Created,
    RegistrationId = registration.Id,
    StudentId = registration.StudentId,
    CourseId = registration.CourseId,
    RemainingSeats = reserve.RemainingSeats,
    OccurredAt = DateTime.UtcNow
};

bool eventPublished = false;

try
{
    using var timeout =
        new CancellationTokenSource(TimeSpan.FromSeconds(15));

    await publisher.PublishAsync(
        registrationEvent, timeout.Token);

    eventPublished = true;
}
catch (Exception ex)
{
    logger.LogError(
        ex,
        "Khong the phat su kien {EventId}",
        registrationEvent.EventId);
}

return Results.Json(new
{
    message = "Dang ky hoc phan thanh cong",
    registrationId = registration.Id,
    registration.StudentId,
    registration.CourseId,
    registration.Status,
    remainingSeats = reserve.RemainingSeats,
    eventPublished
}, statusCode: 201);
});
// Huy dang ky hoc phan
app.MapDelete("/registrations/{id:int}", async (
    int id,
    RegistrationDbContext db,
    CourseCapacity.CourseCapacityClient client,
    IEventPublisher publisher,
    ILogger<Program> logger) =>
{
    // Tim ban ghi dang ky
    var registration = await db.Registrations
        .AsNoTracking()
        .FirstOrDefaultAsync(r => r.Id == id);

    if (registration == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay dang ky"
        });
    }

    // Kiem tra da huy hay chua
    if (registration.Status == "Cancelled")
    {
        return Results.Conflict(new
        {
            message = "Dang ky nay da duoc huy"
        });
    }

    // Cap nhat trang thai co dieu kien
    var affectedRows = await db.Registrations
        .Where(r => r.Id == id
            && r.Status == "Registered")
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(r => r.Status, "Cancelled")
            .SetProperty(r => r.CancelledAt,
                (DateTime?)DateTime.UtcNow));

    if (affectedRows == 0)
    {
        return Results.Conflict(new
        {
            message = "Dang ky khong con hieu luc"
        });
    }

    CapacityResponse release;

    try
    {
        // Goi gRPC de tra lai cho
        release = await client.ReleaseSeatAsync(
            new CapacityRequest
            {
                CourseId = registration.CourseId
            },
            deadline: DateTime.UtcNow.AddSeconds(30));
    }
    catch (RpcException ex)
    {
        logger.LogError(ex,
            "Chua xac dinh ket qua tra cho cua dang ky {Id}",
            id);

        return Results.Json(new
        {
            message = "Can kiem tra lai trang thai tra cho"
        }, statusCode: 503);
    }

    if (!release.Success)
    {
        // Khoi phuc trang thai neu gRPC xac nhan
        // viec tra cho khong thanh cong
        await db.Registrations
            .Where(r => r.Id == id
                && r.Status == "Cancelled")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, "Registered")
                .SetProperty(r => r.CancelledAt,
                    (DateTime?)null));

        return Results.Conflict(new
        {
            message = "Khong the tra lai cho hoc phan"
        });
    }

    logger.LogInformation(
        "Registration {RegistrationId} cancelled",
        id);
    // Tao su kien huy dang ky hoc phan
var registrationEvent = new RegistrationEvent
{
    EventType = RegistrationEventTypes.Cancelled,
    RegistrationId = registration.Id,
    StudentId = registration.StudentId,
    CourseId = registration.CourseId,
    RemainingSeats = release.RemainingSeats,
    OccurredAt = DateTime.UtcNow
};

bool eventPublished = false;

try
{
    using var timeout =
        new CancellationTokenSource(TimeSpan.FromSeconds(15));

    await publisher.PublishAsync(
        registrationEvent, timeout.Token);

    eventPublished = true;
}
catch (Exception ex)
{
    logger.LogError(
        ex,
        "Khong the phat su kien {EventId}",
        registrationEvent.EventId);
}

return Results.Ok(new
{
    message = "Huy dang ky thanh cong",
    registrationId = id,
    registration.StudentId,
    registration.CourseId,
    status = "Cancelled",
    remainingSeats = release.RemainingSeats,
    eventPublished
});

});
// Lay danh sach hoc phan da dang ky cua sinh vien
app.MapGet("/students/{studentId:int}/registrations", async (
    int studentId,
    RegistrationDbContext db) =>
{
    // Kiem tra sinh vien
    var studentExists = await db.Students
        .AnyAsync(s => s.Id == studentId);

    if (!studentExists)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay sinh vien"
        });
    }

    // Lay danh sach hoc phan dang ky
    var registrations = await db.Registrations
        .AsNoTracking()
        .Where(r => r.StudentId == studentId
            && r.Status == "Registered")
        .OrderBy(r => r.Id)
        .Select(r => new
        {
            registrationId = r.Id,
            r.StudentId,
            r.CourseId,
            r.Course.CourseCode,
            r.Course.CourseName,
            r.Course.Lecturer,
            r.Course.Credits,
            r.Status,
            r.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(registrations);
});
app.Run();