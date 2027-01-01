using Microsoft.EntityFrameworkCore;

namespace Registration.Api.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<RegistrationDbContext>();

        logger.LogInformation(
            "Starting database initialization");

        // Tu dong ap dung EF Core Migration
        await db.Database.MigrateAsync();

        logger.LogInformation(
            "Database migrations completed");

        // Thu muc chua cac file SQL
        var databaseFolder = Path.Combine(
            AppContext.BaseDirectory,
            "database");

        // Khoi tao bang AuditLogs
        var auditSql = await File.ReadAllTextAsync(
            Path.Combine(databaseFolder, "audit.sql"));

        await db.Database.ExecuteSqlRawAsync(auditSql);

        logger.LogInformation(
            "Audit table initialized");

        // Chi tao du lieu mau khi duoc bat
        // va chua co tai khoan trong database
        if (configuration.GetValue<bool>(
                "Database:SeedDemoData")
            && !await db.Users.AnyAsync())
        {
            var seedSql = await File.ReadAllTextAsync(
                Path.Combine(databaseFolder, "seed.sql"));

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            await db.Database.ExecuteSqlRawAsync(seedSql);

            // Khoi tao tai khoan Admin va Student
            await UserSeeder.SeedAsync(
                db, configuration);

            await transaction.CommitAsync();

            logger.LogInformation(
                "Demo data and accounts initialized");
        }
        else
        {
            logger.LogInformation(
                "Demo data initialization skipped");
        }

        logger.LogInformation(
            "Database initialization completed");
    }
}