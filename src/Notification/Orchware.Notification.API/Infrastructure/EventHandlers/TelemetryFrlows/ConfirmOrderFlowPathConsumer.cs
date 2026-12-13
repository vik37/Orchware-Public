using IntegrationEvents.TelemetryEvents;
using MassTransit;
using Orchware.Notification.API.Abstraction;
using Orchware.Notification.API.Models.Constants;

namespace Orchware.Notification.API.Infrastructure.EventHandlers.TelemetryFrlows;

public class ConfirmOrderFlowPathConsumer : IConsumer<ConfirmOrderFlowPath>
{
	private readonly ILogger<ConfirmOrderFlowPathConsumer> _logger;
	private readonly IOrderTelemetryFlowService _orderTelemetryFlow;

	public ConfirmOrderFlowPathConsumer(ILogger<ConfirmOrderFlowPathConsumer> logger, IOrderTelemetryFlowService orderTelemetryFlow)
	{
		_logger = logger;
		_orderTelemetryFlow = orderTelemetryFlow;
	}

	public async Task Consume(ConsumeContext<ConfirmOrderFlowPath> context)
	{
		var orderFlow = context.Message;

		int statusId = (int)orderFlow.Status;

		var status = ConfirmOrderFlowPathDiagramStatus.FromId(statusId);

		if (orderFlow is null)
		{
			_logger.LogError("Missing {Type} consumer message", nameof(ConfirmOrderFlowPathConsumer));
			return;
		}

		await _orderTelemetryFlow.Send(new Models.ConfirmOrderFlowPathDiagram
		{
			OrderId = orderFlow.OrderId,
			Node = orderFlow.Node,
			Edge = orderFlow.Edge,
			Service = orderFlow.Service
		}, status);
	}
}

