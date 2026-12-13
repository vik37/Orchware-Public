using IntegrationEvents.IntegrationEvents.Invoice;
using IntegrationEvents.TelemetryEvents;
using MassTransit;
using Microsoft.Extensions.Logging;
using Orchware.Backoffice.Domain.Entities.Orders;

namespace Orchware.Backoffice.Infrastructure.IntegrationEvents.EventConsumers;

public class InvoiceSentIntegrationEventConsumer : IConsumer<InvoiceSentIntegrationEvent>
{
	private readonly ILogger<OrderRequestedIntegrationEventConsumer> _logger;
	private readonly IOrderRepository _orderRepository;

	public InvoiceSentIntegrationEventConsumer(ILogger<OrderRequestedIntegrationEventConsumer> logger,
		IOrderRepository orderRepository)
	{
		_logger = logger;
		_orderRepository = orderRepository;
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

		#region Draw Diagram Logic
		bool drawingDiagram = context.Message.DrawingDiagram;

		if (drawingDiagram)
		{
			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "bus-queue",
				Edge = "e-8c",
				Service = "Broker",
				Status = ConfirmOrderLiveFlowPathStatus.Completed
			});

			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "consumer-invoice-sent",
				Edge = "e-18",
				Service = "Backoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Active
			});
		}
		#endregion

		var order = await _orderRepository.GetByOrderNumber(context.Message.OrderNumber);

		if (order is null)
		{
			_logger.LogWarning(
					"Order with {OrderNumber} Order Number does not exist. Skipping event {EventId}",
					context.Message.OrderNumber, context.MessageId);

			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await context.Publish(new ConfirmOrderFlowPath
				{
					OrderId = context.Message.OrderId,
					Node = "consumer-invoice-sent",
					Edge = "e-18",
					Service = "Backoffice",
					Status = ConfirmOrderLiveFlowPathStatus.Completed
				});
			}
			#endregion

			return;
		}

		bool shouldChangeStatus = string.IsNullOrEmpty(context.Message.InstallmentCode) ||
							   context.Message.InstallmentCode.EndsWith("-01");

		if (shouldChangeStatus)
		{
			if (order.Status != OrderStatus.InPreparation)
				order.SetStatus(OrderStatus.InPreparation);
		}
		else
		{
			_logger.LogInformation("Processing installment {InstallmentCode}. Skipping status change as it is not the first installment.", context.Message.InstallmentCode);
		}

		if (string.IsNullOrEmpty(context.Message.InstallmentCode))
		{
			order.PaymentInfo.SetInvoiceUrl(context.Message.InvoiceUrl);
			_logger.LogInformation("Blob URL File was successfully added to installment.");
		}
		else
		{
			order.PaymentInfo.SetInvoiceUrl(context.Message.InstallmentCode, context.Message.InvoiceUrl);
			_logger.LogInformation("Blob URL File was successfully added to payment");
		}

		#region Draw Diagram Logic
		if (drawingDiagram)
		{
			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "db-backoffice",
				Edge = "e-18b",
				Service = "Backoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Active
			});
		}
		#endregion

		await _orderRepository.UpdateAsync(order);
		await _orderRepository.UnitOfWork.SaveChangesAsync();

		#region Draw Diagram Logic
		if (drawingDiagram)
		{
			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "db-backoffice",
				Edge = "e-18b",
				Service = "Backoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Completed
			});

			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "consumer-invoice-sent",
				Edge = "e-18",
				Service = "Backoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Completed
			});
		}
		#endregion
	}
}
