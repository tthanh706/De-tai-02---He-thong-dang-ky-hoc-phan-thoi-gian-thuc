using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using CourseCapacity.Service.Data;
using CourseCapacity.Service.Services;

var builder = WebApplication.CreateBuilder(args);

// Cau hinh HTTP/2 cho gRPC
builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(endpoint =>
    {
        endpoint.Protocols = HttpProtocols.Http2;
    });
});

// Dang ky gRPC
builder.Services.AddGrpc();

// Ket noi PostgreSQL
builder.Services.AddDbContext<CapacityDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

var app = builder.Build();

// Dang ky gRPC Service
app.MapGrpcService<CapacityGrpcService>();

app.MapGet("/health", async (
    CapacityDbContext db,
    CancellationToken cancellationToken) =>
{
    var databaseConnected =
        await db.Database.CanConnectAsync(cancellationToken);

    if (!databaseConnected)
    {
        return Results.Json(new
        {
            service = "Course Capacity Service",
            status = "Unhealthy",
            database = "Disconnected"
        }, statusCode: 503);
    }

    return Results.Ok(new
    {
        service = "Course Capacity Service",
        status = "Healthy",
        database = "Connected"
    });
});

app.Run();