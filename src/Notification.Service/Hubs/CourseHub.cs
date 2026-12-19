using Microsoft.AspNetCore.SignalR;

namespace Notification.Service.Hubs;

public class CourseHub : Hub
{
    private readonly ILogger<CourseHub> _logger;

    public CourseHub(ILogger<CourseHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "Client connected: {ConnectionId}",
            Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public async Task JoinCourse(int courseId)
    {
        if (courseId <= 0)
        {
            throw new HubException("CourseId khong hop le");
        }

        string groupName = $"course-{courseId}";

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName);

        _logger.LogInformation(
            "Client {ConnectionId} joined {GroupName}",
            Context.ConnectionId,
            groupName);
    }

    public async Task LeaveCourse(int courseId)
    {
        string groupName = $"course-{courseId}";

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            groupName);

        _logger.LogInformation(
            "Client {ConnectionId} left {GroupName}",
            Context.ConnectionId,
            groupName);
    }

    public override async Task OnDisconnectedAsync(
        Exception? exception)
    {
        _logger.LogInformation(
            "Client disconnected: {ConnectionId}",
            Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }
}