using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

public class ChatHub : Hub
{
    private static readonly ConcurrentDictionary<string, string> RoomModerators =
        new ConcurrentDictionary<string, string>();

    private static readonly ConcurrentDictionary<string, List<Message>> RoomMessages =
        new ConcurrentDictionary<string, List<Message>>();

    public async Task JoinRoom(string roomName, string user)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomName);

        RoomMessages.TryAdd(roomName, new List<Message>());
        await Clients.Group(roomName).SendAsync("ReceiveMessage", "System", $"{user} вошёл в комнату {roomName}");
    }

    public Task SendMessageToRoom(string roomName, string user, string message)
    {
        var msg = new Message { Id = Guid.NewGuid().ToString(), User = user, Text = message };
        RoomMessages[roomName].Add(msg);

        return Clients.Group(roomName).SendAsync("ReceiveMessage", user, message, msg.Id);
    }

    public Task MakeModerator(string roomName, string user)
    {
        RoomModerators[roomName] = user;
        return Clients.Group(roomName).SendAsync("ReceiveMessage", "System", $"{user} назначен модератором комнаты");
    }

    public Task EditMessage(string roomName, string user, string messageId, string newText)
    {
        if (RoomModerators.TryGetValue(roomName, out var moderator) && moderator == user)
        {
            var msg = RoomMessages[roomName].FirstOrDefault(m => m.Id == messageId);
            if (msg != null)
            {
                msg.Text = newText;
                return Clients.Group(roomName).SendAsync("EditMessage", messageId, newText);
            }
        }
        return Task.CompletedTask;
    }

    public Task DeleteMessage(string roomName, string user, string messageId)
    {
        if (RoomModerators.TryGetValue(roomName, out var moderator) && moderator == user)
        {
            RoomMessages[roomName].RemoveAll(m => m.Id == messageId);
            return Clients.Group(roomName).SendAsync("DeleteMessage", messageId);
        }
        return Task.CompletedTask;
    }
}

public class Message
{
    public string Id { get; set; }
    public string User { get; set; }
    public string Text { get; set; }
}
