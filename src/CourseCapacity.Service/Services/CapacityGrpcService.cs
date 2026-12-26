using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using CourseCapacity.Service.Data;
using Registration.Contracts.Grpc;

namespace CourseCapacity.Service.Services;

public class CapacityGrpcService
    : global::Registration.Contracts.Grpc.CourseCapacity.CourseCapacityBase
{
    private readonly CapacityDbContext _db;
    private readonly ILogger<CapacityGrpcService> _logger;

    public CapacityGrpcService(
        CapacityDbContext db,
        ILogger<CapacityGrpcService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Kiem tra so cho con lai
    public override async Task<CapacityResponse> CheckCapacity(
        CapacityRequest request,
        ServerCallContext context)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CourseId);

        if (course == null)
        {
            return new CapacityResponse
            {
                Success = false,
                Message = "Khong tim thay lop hoc phan",
                CourseId = request.CourseId
            };
        }

        bool available = course.RegisteredCount < course.Capacity;

        return new CapacityResponse
        {
            Success = available,
            Message = available
                ? "Lop hoc phan con cho"
                : "Lop hoc phan da het cho",

            CourseId = course.Id,
            Capacity = course.Capacity,
            RegisteredCount = course.RegisteredCount,
            RemainingSeats = course.RemainingSeats
        };
    }

    // Giu mot cho dang ky
    public override async Task<CapacityResponse> ReserveSeat(
        CapacityRequest request,
        ServerCallContext context)
    {
        var affectedRows = await _db.Courses
            .Where(c => c.Id == request.CourseId
                && c.RegisteredCount < c.Capacity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    c => c.RegisteredCount,
                    c => c.RegisteredCount + 1));

        if (affectedRows == 0)
        {
            return await GetResult(
                request.CourseId,
                false,
                "Khong the giu cho");
        }

        _logger.LogInformation(
            "Reserved seat for course {CourseId}",
            request.CourseId);

        return await GetResult(
            request.CourseId,
            true,
            "Giu cho thanh cong");
    }

    // Tra lai mot cho
    public override async Task<CapacityResponse> ReleaseSeat(
        CapacityRequest request,
        ServerCallContext context)
    {
        var affectedRows = await _db.Courses
            .Where(c => c.Id == request.CourseId
                && c.RegisteredCount > 0)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    c => c.RegisteredCount,
                    c => c.RegisteredCount - 1));

        if (affectedRows == 0)
        {
            return await GetResult(
                request.CourseId,
                false,
                "Khong the tra cho");
        }

        _logger.LogInformation(
            "Released seat for course {CourseId}",
            request.CourseId);

        return await GetResult(
            request.CourseId,
            true,
            "Tra cho thanh cong");
    }

    // Cap nhat suc chua lop hoc phan
public override async Task<CapacityResponse> UpdateCapacity(
    UpdateCapacityRequest request,
    ServerCallContext context)
{
    if (request.CourseId <= 0 || request.NewCapacity <= 0)
    {
        throw new RpcException(new Status(
            StatusCode.InvalidArgument,
            "Suc chua khong hop le"));
    }

    var affectedRows = await _db.Courses
        .Where(c => c.Id == request.CourseId &&
                    c.RegisteredCount <= request.NewCapacity)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(
                c => c.Capacity,
                request.NewCapacity),
            context.CancellationToken);

    if (affectedRows == 0)
    {
        var exists = await _db.Courses.AnyAsync(
            c => c.Id == request.CourseId,
            context.CancellationToken);

        if (!exists)
        {
            throw new RpcException(new Status(
                StatusCode.NotFound,
                "Khong tim thay hoc phan"));
        }

        throw new RpcException(new Status(
            StatusCode.FailedPrecondition,
            "Suc chua moi nho hon so sinh vien da dang ky"));
    }

    _logger.LogInformation(
        "Updated capacity for course {CourseId}: {Capacity}",
        request.CourseId,
        request.NewCapacity);

    return await GetResult(
        request.CourseId,
        true,
        "Cap nhat suc chua thanh cong");
}

    // Lay ket qua sau khi xu ly
    private async Task<CapacityResponse> GetResult(
        int courseId,
        bool success,
        string message)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            return new CapacityResponse
            {
                Success = false,
                Message = "Khong tim thay lop hoc phan",
                CourseId = courseId
            };
        }

        return new CapacityResponse
        {
            Success = success,
            Message = message,
            CourseId = course.Id,
            Capacity = course.Capacity,
            RegisteredCount = course.RegisteredCount,
            RemainingSeats = course.RemainingSeats
        };
    }
}