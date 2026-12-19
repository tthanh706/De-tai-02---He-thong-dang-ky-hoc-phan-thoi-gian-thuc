using Notification.Service.Hubs;
using Notification.Service.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Dang ky SignalR
builder.Services.AddSignalR();

// Dang ky Notification Consumer
builder.Services.AddHostedService<NotificationConsumer>();

// Cau hinh CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:8089",
                "http://127.0.0.1:8089")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors("WebClient");

app.MapGet("/", () => new
{
    service = "Notification Service",
    status = "Running"
});

app.MapHub<CourseHub>("/hubs/courses");

app.Run();