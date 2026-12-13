using IntegrationEvents.TelemetryEvents;
using MassTransit;
using Orchware.Backoffice.Domain.Enums;
using Orchware.Backoffice.Domain.Primitives;

namespace Orchware.Backoffice.Infrastructure.IntegrationEvents.TelemetryEvents;

public class TelemetryEventPublisher : ITelemetryEventPublisher
{
	private readonly IPublishEndpoint _publishEndpoint;

	public TelemetryEventPublisher(IPublishEndpoint publishEndpoint)
	{
		_publishEndpoint = publishEndpoint;
	}

	public async Task Pusblish(string orderId, string node, string? edge, 
		ConfirmOrderFlowDiagramPathStatus status = ConfirmOrderFlowDiagramPathStatus.Active)
	{
		var confirmOrderFlowPath = new ConfirmOrderFlowPath
		{
			OrderId = orderId,
			Node = node,
			Edge = edge,
			Status = (ConfirmOrderLiveFlowPathStatus)status,
			Service = "Backoffice"
		};

		await _publishEndpoint.Publish(confirmOrderFlowPath);
	}
}
