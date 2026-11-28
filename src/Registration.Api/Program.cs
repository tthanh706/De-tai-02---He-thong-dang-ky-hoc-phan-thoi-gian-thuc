using Microsoft.EntityFrameworkCore;
using Registration.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Ket noi PostgreSQL
builder.Services.AddDbContext<RegistrationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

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

// Lay chi tiet lop hoc phan theo ID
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
            message = "Không tìm thấy lớp học phần"
        });
    }

    return Results.Ok(course);
});

app.Run();