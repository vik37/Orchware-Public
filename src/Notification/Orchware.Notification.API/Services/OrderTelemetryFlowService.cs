using Microsoft.AspNetCore.SignalR;
using Orchware.Notification.API.Abstraction;
using Orchware.Notification.API.Hubs;
using Orchware.Notification.API.Models;
using Orchware.Notification.API.Models.Constants;

namespace Orchware.Notification.API.Services;

public class OrderTelemetryFlowService : IOrderTelemetryFlowService
{
	private readonly IHubContext<OrderTelemetryHub> _hubContext;

	public OrderTelemetryFlowService(IHubContext<OrderTelemetryHub> hubContext)
	{
		_hubContext = hubContext;
	}

	public async Task Send(ConfirmOrderFlowPathDiagram confirmOrderFlowPath, ConfirmOrderFlowPathDiagramStatus status)
	{
		confirmOrderFlowPath.Status = status.Value;
		await _hubContext.Clients.Group("manager").SendAsync("OrderTelemetryFlow", confirmOrderFlowPath);
	}
}
