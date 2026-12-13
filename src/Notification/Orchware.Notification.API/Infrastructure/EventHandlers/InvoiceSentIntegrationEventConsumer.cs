using IntegrationEvents.IntegrationEvents.Invoice;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Orchware.Notification.API.Abstraction;
using Orchware.Notification.API.Models;
using Orchware.Notification.API.Models.Constants;

namespace Orchware.Notification.API.Infrastructure.EventHandlers;

public class InvoiceSentIntegrationEventConsumer : IConsumer<InvoiceSentIntegrationEvent>
{
	private readonly INotificationService _notificationService;
	private readonly ILogger<InvoiceSentIntegrationEvent> _logger;
	private readonly IOrderTelemetryFlowService _orderTelemetryFlow;

	public InvoiceSentIntegrationEventConsumer(INotificationService notificationService, ILogger<InvoiceSentIntegrationEvent> logger,
		IOrderTelemetryFlowService orderTelemetryFlow)
	{
		_notificationService = notificationService;
		_logger = logger;
		_orderTelemetryFlow = orderTelemetryFlow;
	}

	public async Task Consume(ConsumeContext<InvoiceSentIntegrationEvent> context)
	{
		if (context.Message == null || string.IsNullOrWhiteSpace(context.Message.OrderNumber))
		{
			_logger.LogWarning(
				"Skipping {Event}. Message or OrderNumber is empty.",
				nameof(InvoiceSentIntegrationEvent));
			return;
		}

		bool drawingDiagram = context.Message.DrawingDiagram;

		try
		{
			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "bus-queue",
					Edge = "e-8c",
					Service = "Broker"
				}, ConfirmOrderFlowPathDiagramStatus.Completed);

				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "notif-cons-warehouse",
					Edge = "e-11b",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Active);
			}
			#endregion

			var orderNumber = context.Message.OrderNumber?.TrimStart('#');
			var notification = new NotificationModel
			{
				Title = "New order for preparation.",
				Message = "Good morning, warehouse workers. We just received a new order for preparation. Please have one of you pick it up and start packing. Order at the URL below.",
				ActionUrl = $"/order/warehouseman/{orderNumber}",
				Icon = "people-carry-box"
			};

			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "notif-hub",
					Edge = "e-11c",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Active);
			}
			#endregion

			await _notificationService.SendToRole("warehouseman", notification, context.Message.Id);

			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "warehouse-msg",
					Edge = "e-11d",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Completed);

				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "notif-hub",
					Edge = "e-11c",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Completed);

				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "notif-cons-warehouse",
					Edge = "e-11b",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Completed);
			}
			#endregion

			_logger.LogInformation("Notification for Order {OrderNum} sent to Warehouse", context.Message.OrderNumber);
		}
		catch (DbUpdateException ex)
		{
			_logger.LogWarning("Prevent duplication message {Message}", ex.Message);
		}
		catch (Exception ex)
		{
			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "notif-cons-warehouse",
					Edge = "e-11c",
					Service = "Notification"
				}, ConfirmOrderFlowPathDiagramStatus.Error);

				await _orderTelemetryFlow.Send(new ConfirmOrderFlowPathDiagram
				{
					OrderId = context.Message.OrderId,
					Node = "err-flow",
					Edge = "e-22",
					Service = "Error"
				}, ConfirmOrderFlowPathDiagramStatus.Error);
			}
			#endregion

			_logger.LogWarning(ex, "Something wrong happend {EventType} during Notification Proccessing. Message: {Message}", typeof(InvoiceSentIntegrationEvent), ex.Message);
		}
	}
}
