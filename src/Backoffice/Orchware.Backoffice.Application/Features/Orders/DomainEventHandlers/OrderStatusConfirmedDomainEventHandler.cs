using MediatR;
using Orchware.Backoffice.Application.Features.Shared.Contract.IntegrationEventProducers;
using Orchware.Backoffice.Domain.Enums;
using Orchware.Backoffice.Domain.Events;
using Orchware.Backoffice.Domain.Primitives;

namespace Orchware.Backoffice.Application.Features.Orders.DomainEventHandlers;

public class OrderStatusConfirmedDomainEventHandler : INotificationHandler<OrderConfirmedDomainEvent>
{
	private readonly IIntegrationEventProducer _integrationEventProducer;
	private readonly ITelemetryEventPublisher _telemetryEventPublicher;

	public OrderStatusConfirmedDomainEventHandler(IIntegrationEventProducer integrationEventProducer, ITelemetryEventPublisher telemetryEventPublisher)
	{
		_integrationEventProducer = integrationEventProducer;
		_telemetryEventPublicher = telemetryEventPublisher;
	}

	public async Task Handle(OrderConfirmedDomainEvent @event, CancellationToken cancellationToken)
	{
		var orderId = @event.Order.Id.ToString();

		#region Draw Diagram Logic - Active
		await _telemetryEventPublicher.Pusblish(orderId, "ev-order-confirmed", "e-3", ConfirmOrderFlowDiagramPathStatus.Active);
		await _telemetryEventPublicher.Pusblish(orderId, "pub-order-confirmed", "e-4", ConfirmOrderFlowDiagramPathStatus.Active);
		await _telemetryEventPublicher.Pusblish(orderId, "bus-queue", "e-4b", ConfirmOrderFlowDiagramPathStatus.Active);
		#endregion

		await _integrationEventProducer.PublishOrderConfirmed(@event.Order.Id, @event.Order.OrderNumber);

		#region Draw Diagram Logic - Completed
		await _telemetryEventPublicher.Pusblish(
			orderId,
			"pub-order-confirmed",
			"e-4",
			ConfirmOrderFlowDiagramPathStatus.Completed);

		await _telemetryEventPublicher.Pusblish(
			orderId,
			"ev-order-confirmed",
			"e-3",
			ConfirmOrderFlowDiagramPathStatus.Completed);
		#endregion
	}
}
