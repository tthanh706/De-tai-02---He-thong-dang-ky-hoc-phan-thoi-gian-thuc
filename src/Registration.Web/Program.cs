var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Cho phep truy cap cac file trong wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/", () => "Registration Web - Running");

app.Run();