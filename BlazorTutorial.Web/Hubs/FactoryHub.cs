using BlazorTutorial.Application.DTOs;
using Microsoft.AspNetCore.SignalR;

namespace BlazorTutorial.Web.Hubs;

public sealed class FactoryHub(ILogger<FactoryHub> logger) : Hub
{
    public override async Task OnConnectedAsync()
    {
        logger.LogInformation("SignalR 클라이언트 연결됨: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        logger.LogInformation("SignalR 클라이언트 연결 해제됨: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task BroadcastTelemetryAsync(TelemetryItemDto telemetry, NotificationItemDto? notification)
    {
        await Clients.All.SendAsync("ReceiveTelemetry", telemetry, notification);
    }
}
