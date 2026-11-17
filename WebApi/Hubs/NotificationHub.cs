using System.Collections.Concurrent;

namespace WebApi.Hubs;

public class NotificationHub(ILogger<NotificationHub> logger) : Microsoft.AspNetCore.SignalR.Hub
{
    private static readonly Dictionary<string, string> ConnectionRooms = new();
    public static readonly ConcurrentDictionary<string, string> UserLanguages = new();

    public async Task SetLanguage(string languageCode)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            UserLanguages[userId] = languageCode;
            Console.WriteLine($"User {userId} chosse language: {languageCode}");
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userIdString = Context.UserIdentifier;
        logger.LogInformation("User {UserId} connected ", userIdString);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            UserLanguages.TryRemove(userId, out _);
            logger.LogInformation("User {UserId} disconnected, language preference removed.", userId);
        }

        ConnectionRooms.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinRoom(NotificationData notificationData)
    {
        var connectionId = Context.ConnectionId;

        // Only allow one room
        await LeaveRoom(notificationData);

        await Groups.AddToGroupAsync(connectionId, notificationData.RoomName);
        ConnectionRooms[connectionId] = notificationData.RoomName;
    }

    public async Task LeaveRoom(NotificationData notificationData)
    {
        var connectionId = Context.ConnectionId;

        if (ConnectionRooms.TryGetValue(connectionId, out var currentRoomName))
        {
            await Groups.RemoveFromGroupAsync(connectionId, currentRoomName);
            ConnectionRooms.Remove(connectionId);
        }
    }
}

public class NotificationData
{
    public required string RoomName { get; set; }
}