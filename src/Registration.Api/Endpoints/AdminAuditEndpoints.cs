
using Npgsql;

namespace Registration.Api.Endpoints;

public static class AdminAuditEndpoints
{
    public static void MapAdminAuditEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/admin/audit-logs")
            .RequireAuthorization("AdminOnly");

        group.MapGet("", async (
            int? studentId,
            int? courseId,
            string? eventType,
            int? limit,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            int maxRows = Math.Clamp(limit ?? 50, 1, 500);

            var connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Missing database connection string");

            await using var connection =
                new NpgsqlConnection(connectionString);

            await connection.OpenAsync(cancellationToken);

            string sql = """
                SELECT
                    "Id",
                    "EventId",
                    "EventType",
                    "RegistrationId",
                    "StudentId",
                    "CourseId",
                    "RemainingSeats",
                    "OccurredAt",
                    "ProcessedAt"
                FROM "AuditLogs"
                WHERE 1 = 1
                """;

            await using var command =
                new NpgsqlCommand();

            command.Connection = connection;

            if (studentId.HasValue)
            {
                sql += " AND \"StudentId\" = @studentId";

                command.Parameters.AddWithValue(
                    "studentId", studentId.Value);
            }

            if (courseId.HasValue)
            {
                sql += " AND \"CourseId\" = @courseId";

                command.Parameters.AddWithValue(
                    "courseId", courseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(eventType))
            {
                sql += " AND \"EventType\" = @eventType";

                command.Parameters.AddWithValue(
                    "eventType", eventType);
            }

            sql += " ORDER BY \"Id\" DESC LIMIT @limit";

            command.Parameters.AddWithValue(
                "limit", maxRows);

            command.CommandText = sql;

            await using var reader =
                await command.ExecuteReaderAsync(
                    cancellationToken);

            var logs = new List<object>();

            while (await reader.ReadAsync(cancellationToken))
            {
                logs.Add(new
                {
                    Id = reader.GetInt64(0),
                    EventId = reader.GetGuid(1),
                    EventType = reader.GetString(2),
                    RegistrationId = reader.GetInt32(3),
                    StudentId = reader.GetInt32(4),
                    CourseId = reader.GetInt32(5),
                    RemainingSeats = reader.GetInt32(6),
                    OccurredAt = reader.GetDateTime(7),
                    ProcessedAt = reader.GetDateTime(8)
                });
            }

            return Results.Ok(logs);
        });
    }
}
