var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Cho phep truy cap giao dien trong wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Kiem tra trang thai Web
app.MapGet("/health", () => Results.Ok(new
{
    service = "Registration.Web",
    status = "Healthy"
}));

app.Run();