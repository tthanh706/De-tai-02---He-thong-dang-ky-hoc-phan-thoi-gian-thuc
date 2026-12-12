using Npgsql;
using Registration.Contracts.Events;

namespace Audit.Worker.Data;

public sealed class AuditRepository
{
    private readonly string _connectionString;

    public AuditRepository(IConfiguration configuration)
    {
        _connectionString = configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Missing database connection string");
    }

    public async Task<bool> SaveAsync(
        RegistrationEvent registrationEvent,
        CancellationToken cancellationToken)
    {
        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        const string sql = """
            INSERT INTO "AuditLogs"
            (
                "EventId",
                "EventType",
                "RegistrationId",
                "StudentId",
                "CourseId",
                "RemainingSeats",
                "OccurredAt",
                "ProcessedAt"
            )
            VALUES
            (
                @eventId,
                @eventType,
                @registrationId,
                @studentId,
                @courseId,
                @remainingSeats,
                @occurredAt,
                NOW()
            )
            ON CONFLICT ("EventId") DO NOTHING;
            """;

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue(
            "eventId", registrationEvent.EventId);

        command.Parameters.AddWithValue(
            "eventType", registrationEvent.EventType);

        command.Parameters.AddWithValue(
            "registrationId", registrationEvent.RegistrationId);

        command.Parameters.AddWithValue(
            "studentId", registrationEvent.StudentId);

        command.Parameters.AddWithValue(
            "courseId", registrationEvent.CourseId);

        command.Parameters.AddWithValue(
            "remainingSeats", registrationEvent.RemainingSeats);

        command.Parameters.AddWithValue(
            "occurredAt", registrationEvent.OccurredAt);

        int affectedRows =
            await command.ExecuteNonQueryAsync(cancellationToken);

        return affectedRows > 0;
    }
}