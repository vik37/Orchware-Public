using Microsoft.AspNetCore.SignalR;
using Orchware.Notification.API.Settings;
using System.Diagnostics;
using System.Security.Claims;

namespace Orchware.Notification.API.Hubs;

public class OrderTelemetryHub : Hub
{
	private const string ManagerRole = "manager";

	public override async Task OnConnectedAsync()
	{
		SignalRTelemetry.ActiveConnections.Add(1);

		using var activity =
			SignalRTelemetry.ActivitySource.StartActivity("signalr.connect");

		activity?.SetTag("connection.id", Context.ConnectionId);
		activity?.SetTag("user.id", Context.UserIdentifier);

		var isAuthenticated = Context.User?.Identity?.IsAuthenticated == true;
		activity?.SetTag("authenticated", isAuthenticated);

		if (!isAuthenticated)
			Console.WriteLine("[SignalR] WARNING: User is NOT authenticated!");

		var roles = Context.User?.Claims
			.Where(c => c.Type == "role" || c.Type == ClaimTypes.Role)
			.Select(c => c.Value)
			.Where(v => !string.IsNullOrWhiteSpace(v))
			.ToList() ?? new List<string>();

		activity?.SetTag("roles.count", roles.Count);

		var isManager = roles.Any(r => string.Equals(r, ManagerRole, StringComparison.OrdinalIgnoreCase));
		activity?.SetTag("is.manager", isManager);

		if (isManager)
		{
			await Groups.AddToGroupAsync(Context.ConnectionId, ManagerRole);
			activity?.SetTag("signalr.group", ManagerRole);
			Console.WriteLine($"[SignalR] Added {Context.ConnectionId} to group: {ManagerRole}");
		}
		else
		{
			Console.WriteLine($"[SignalR] Skipped group assignment for {Context.ConnectionId} (not Manager).");
		}

		await base.OnConnectedAsync();
	}

	public override async Task OnDisconnectedAsync(Exception? exception)
	{
		SignalRTelemetry.ActiveConnections.Add(-1);

		using var activity =
			SignalRTelemetry.ActivitySource.StartActivity("signalr.disconnect");

		activity?.SetTag("connection.id", Context.ConnectionId);
		activity?.SetTag("user.id", Context.UserIdentifier);

		if (exception != null)
		{
			activity?.AddException(exception);
			activity?.SetStatus(ActivityStatusCode.Error);
		}

		await base.OnDisconnectedAsync(exception);
	}
}
