using Registration.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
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

// Dang ky Outbox Publisher Worker
builder.Services.AddHostedService<OutboxPublisherWorker>();

// Doc cau hinh JWT
var jwtIssuer =
    builder.Configuration["Jwt:Issuer"]!;

var jwtAudience =
    builder.Configuration["Jwt:Audience"]!;

var jwtKey = Convert.FromBase64String(
    builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "Chua cau hinh khoa JWT"));

var signingKey = new SymmetricSecurityKey(jwtKey);

// Dang ky PasswordHasher
builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>>();

// Cau hinh xac thuc JWT
builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ValidAlgorithms = new[]
                {
                    SecurityAlgorithms.HmacSha256
                },

                NameClaimType = "name",
                RoleClaimType = "role",

                ClockSkew = TimeSpan.Zero
            };

            // Kiem tra trang thai tai khoan
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                if (!int.TryParse(
                    principal?.FindFirst("sub")?.Value,
                    out int userId))
                {
                    context.Fail("Token khong hop le");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<RegistrationDbContext>();

                var user = await db.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        u => u.Id == userId,
                        context.HttpContext.RequestAborted);

                if (user == null || !user.IsActive)
                {
                    context.Fail("Tai khoan da bi khoa hoac khong ton tai");
                    return;
                }

                if (user.Role != principal?.FindFirst("role")?.Value ||
                    user.StudentId?.ToString() !=
                        principal?.FindFirst("studentId")?.Value)
                {
                    context.Fail("Thong tin tai khoan da thay doi");
                }
            }
        };
    });


// Dang ky phan quyen
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(UserRoles.Admin));

    options.AddPolicy("StudentOnly", policy =>
        policy.RequireRole(UserRoles.Student));

    options.AddPolicy("StudentOrAdmin", policy =>
        policy.RequireRole(UserRoles.Student, UserRoles.Admin));
});

// Cau hinh CORS cho Registration.Web
builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
    {
        policy.WithOrigins("http://localhost:8089")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Tu dong khoi tao database neu duoc cau hinh
if (app.Configuration.GetValue<bool>(
        "Database:Initialize"))
{
    await DatabaseInitializer.InitializeAsync(
        app.Services,
        app.Configuration,
        app.Logger);
}

app.UseCors("WebClient");

app.UseAuthentication();

app.UseAuthorization();

// Khoi tao tai khoan trong moi truong Development
if (app.Configuration.GetValue<bool>("SeedUsers:Enabled"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Chi cho phep seed tai khoan trong Development");
    }

    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<RegistrationDbContext>();

    await UserSeeder.SeedAsync(db, app.Configuration);

    app.Logger.LogInformation(
        "Khoi tao tai khoan thanh cong");

    return;
}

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

app.MapGet("/health", async (
    RegistrationDbContext db,
    CancellationToken cancellationToken) =>
{
    var databaseConnected =
        await db.Database.CanConnectAsync(cancellationToken);

    if (!databaseConnected)
    {
        return Results.Json(new
        {
            service = "Registration API",
            status = "Unhealthy",
            database = "Disconnected"
        }, statusCode: 503);
    }

    return Results.Ok(new
    {
        service = "Registration API",
        status = "Healthy",
        database = "Connected"
    });
});

// Lay danh sach lop hoc phan
app.MapGet("/courses", async (RegistrationDbContext db) =>
{
    var courses = await db.Courses
        .AsNoTracking()
        .OrderBy(c => c.Id)
        .ToListAsync();

    return Results.Ok(courses);
}).RequireAuthorization("StudentOrAdmin");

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
}).RequireAuthorization("StudentOrAdmin");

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
    ClaimsPrincipal principal,
    RegistrationDbContext db,
    CourseCapacity.CourseCapacityClient client,
    ILogger<Program> logger) =>
{

        // Kiem tra danh tinh sinh vien tu JWT
    if (!int.TryParse(
        principal.FindFirst("studentId")?.Value,
        out int currentStudentId))
    {
        return Results.Forbid();
    }

    // Ngan sinh vien dang ky ho nguoi khac
    if (request.StudentId != currentStudentId)
    {
        return Results.Forbid();
    }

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
    await using var transaction =
        await db.Database.BeginTransactionAsync();

    // Luu thong tin dang ky
    await db.SaveChangesAsync();

    // Tao su kien dang ky
    var registrationEvent = new RegistrationEvent
    {
        EventType = RegistrationEventTypes.Created,
        RegistrationId = registration.Id,
        StudentId = registration.StudentId,
        CourseId = registration.CourseId,
        RemainingSeats = reserve.RemainingSeats,
        OccurredAt = DateTime.UtcNow
    };

    // Luu su kien vao Outbox
    db.OutboxMessages.Add(
        OutboxMessage.Create(registrationEvent));

    await db.SaveChangesAsync();

    // Commit ca dang ky va Outbox
    await transaction.CommitAsync();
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
        return Results.Json(new
        {
            message = "Dang ky hoc phan thanh cong",
            registrationId = registration.Id,
            registration.StudentId,
            registration.CourseId,
            registration.Status,
            remainingSeats = reserve.RemainingSeats,
            eventQueued = true
        }, statusCode: 201);

        }).RequireAuthorization("StudentOnly");

// Huy dang ky hoc phan
app.MapDelete("/registrations/{id:int}", async (
    int id,
    ClaimsPrincipal principal,
    RegistrationDbContext db,
    CourseCapacity.CourseCapacityClient client,
    ILogger<Program> logger) =>
{

    // Kiem tra danh tinh sinh vien tu JWT
    if (!int.TryParse(
        principal.FindFirst("studentId")?.Value,
        out int currentStudentId))
    {
        return Results.Forbid();
    }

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

    // Ngan huy dang ky cua sinh vien khac
    if (registration.StudentId != currentStudentId)
    {
        return Results.Forbid();
    }

    // Kiem tra da huy hay chua
    if (registration.Status == "Cancelled")
    {
        return Results.Conflict(new
        {
            message = "Dang ky nay da duoc huy"
        });
    }

        try
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync();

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

        // Goi gRPC tra lai cho
        var release = await client.ReleaseSeatAsync(
            new CapacityRequest
            {
                CourseId = registration.CourseId
            },
            deadline: DateTime.UtcNow.AddSeconds(30));

        if (!release.Success)
        {
            return Results.Conflict(new
            {
                message = "Khong the tra lai cho hoc phan"
            });
        }

        // Tao su kien huy dang ky
        var registrationEvent = new RegistrationEvent
        {
            EventType = RegistrationEventTypes.Cancelled,
            RegistrationId = registration.Id,
            StudentId = registration.StudentId,
            CourseId = registration.CourseId,
            RemainingSeats = release.RemainingSeats,
            OccurredAt = DateTime.UtcNow
        };

        // Luu su kien vao Outbox
        db.OutboxMessages.Add(
            OutboxMessage.Create(registrationEvent));

        await db.SaveChangesAsync();

        // Commit trang thai huy va Outbox
        await transaction.CommitAsync();

        logger.LogInformation(
            "Registration {RegistrationId} cancelled",
            id);

        return Results.Ok(new
        {
            message = "Huy dang ky thanh cong",
            registrationId = id,
            registration.StudentId,
            registration.CourseId,
            status = "Cancelled",
            remainingSeats = release.RemainingSeats,
            eventQueued = true
        });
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
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Loi huy dang ky {Id}", id);

        return Results.Json(new
        {
            message = "Can kiem tra lai trang thai dang ky"
        }, statusCode: 503);
    }

}).RequireAuthorization("StudentOnly");

// Lay danh sach hoc phan da dang ky cua sinh vien
app.MapGet("/students/{studentId:int}/registrations", async (
    int studentId,
    ClaimsPrincipal principal,
    RegistrationDbContext db) =>
{

        // Kiem tra quyen truy cap
    if (!principal.IsInRole(UserRoles.Admin))
    {
        if (!int.TryParse(
            principal.FindFirst("studentId")?.Value,
            out int currentStudentId))
        {
            return Results.Forbid();
        }

        if (studentId != currentStudentId)
        {
            return Results.Forbid();
        }
    }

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
}).RequireAuthorization("StudentOrAdmin");

// Dang nhap he thong
app.MapPost("/auth/login", async (
    LoginRequest request,
    RegistrationDbContext db,
    IPasswordHasher<User> hasher,
    ILogger<Program> logger) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) ||
        string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message = "Vui lòng nhập tài khoản và mật khẩu"
        });
    }

    string username =
        request.Username.Trim().ToLowerInvariant();

    // Tim tai khoan
    var user = await db.Users
        .FirstOrDefaultAsync(u =>
            u.Username == username);

    if (user == null || !user.IsActive)
    {
        return Results.Json(new
        {
            message = "Tài khoản hoặc mật khẩu không chính xác"
        }, statusCode: 401);
    }

    // Kiem tra mat khau
    var verifyResult = hasher.VerifyHashedPassword(
        user,
        user.PasswordHash,
        request.Password);

    if (verifyResult ==
        PasswordVerificationResult.Failed)
    {
        return Results.Json(new
        {
            message = "Tài khoản hoặc mật khẩu không chính xác"
        }, statusCode: 401);
    }

    // Tao thong tin nguoi dung
    var claims = new List<Claim>
    {
        new Claim(
            JwtRegisteredClaimNames.Sub,
            user.Id.ToString()),

        new Claim("name", user.Username),

        new Claim("role", user.Role),

        new Claim(
            JwtRegisteredClaimNames.Jti,
            Guid.NewGuid().ToString())
    };

    // Them StudentId neu la sinh vien
    if (user.StudentId.HasValue)
    {
        claims.Add(new Claim(
            "studentId",
            user.StudentId.Value.ToString()));
    }

    var now = DateTime.UtcNow;

    var expires = now.AddMinutes(
        builder.Configuration.GetValue<int>(
            "Jwt:ExpiresMinutes", 60));

    var credentials = new SigningCredentials(
        signingKey,
        SecurityAlgorithms.HmacSha256);

    // Tao JWT Token
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        notBefore: now,
        expires: expires,
        signingCredentials: credentials);

    string accessToken =
        new JwtSecurityTokenHandler()
            .WriteToken(token);

    logger.LogInformation(
        "User {Username} logged in with role {Role}",
        user.Username,
        user.Role);

    return Results.Ok(new
    {
        message = "Đăng nhập thành công",
        token = accessToken,
        username = user.Username,
        role = user.Role,
        studentId = user.StudentId,
        expiresAt = expires
    });
}).AllowAnonymous();

// Lay thong tin tai khoan dang dang nhap
app.MapGet("/auth/me", async (
    ClaimsPrincipal principal,
    RegistrationDbContext db) =>
{
    var userIdClaim =
        principal.FindFirst("sub")?.Value;

    if (!int.TryParse(userIdClaim, out int userId))
    {
        return Results.Unauthorized();
    }

    var user = await db.Users
        .AsNoTracking()
        .Include(u => u.Student)
        .FirstOrDefaultAsync(u => u.Id == userId);

    if (user == null || !user.IsActive)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        user.Id,
        user.Username,
        user.Role,
        user.StudentId,
        fullName = user.Student?.FullName ?? "Quản trị viên",
        studentCode = user.Student?.StudentCode,
        className = user.Student?.ClassName
    });
}).RequireAuthorization();

app.MapAdminCourseEndpoints();

app.MapAdminStudentEndpoints();

app.MapAdminStatisticsEndpoints();

app.MapAdminRegistrationEndpoints();

app.MapAdminAuditEndpoints();

app.Run();