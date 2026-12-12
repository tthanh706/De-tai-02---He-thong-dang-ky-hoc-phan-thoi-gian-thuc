using Audit.Worker;
using Audit.Worker.Data;

var builder = Host.CreateApplicationBuilder(args);

// Dang ky thanh phan luu lich su
builder.Services.AddSingleton<AuditRepository>();

// Dang ky dich vu xu ly nen
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();