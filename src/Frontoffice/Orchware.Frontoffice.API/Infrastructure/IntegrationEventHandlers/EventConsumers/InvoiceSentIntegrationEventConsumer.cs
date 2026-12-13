using IntegrationEvents.IntegrationEvents.Invoice;
using IntegrationEvents.IntegrationEvents.Orders;
using IntegrationEvents.TelemetryEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Orchware.Frontoffice.API.Domain;
using Orchware.Frontoffice.API.Infrastructure.Persistence;

namespace Orchware.Frontoffice.API.Infrastructure.IntegrationEventHandlers.EventConsumers;

public class InvoiceSentIntegrationEventConsumer : IConsumer<InvoiceSentIntegrationEvent>
{
	private readonly OrchwareDbContext _dbContext;
	private readonly ILogger<OrderConfirmedIntegrationEvent> _logger;

	public InvoiceSentIntegrationEventConsumer(OrchwareDbContext dbContext,
												ILogger<OrderConfirmedIntegrationEvent> logger)
	{
		_dbContext = dbContext;
		_logger = logger;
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
				Node = "fo-cons-invoice",
				Edge = "e-6",
				Service = "Frontoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Active
			});
		}
		#endregion

		var order = await _dbContext.Order
			.Include(x => x.User)
			.FirstOrDefaultAsync(x => x.OrderNumber == context.Message.OrderNumber);

		if (order == null)
		{
			_logger.LogError(
				"Order not found while processing {Event}. OrderNumber: {OrderNumber}",
				nameof(InvoiceSentIntegrationEvent),
				context.Message.OrderNumber);

			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await context.Publish(new ConfirmOrderFlowPath
				{
					OrderId = context.Message.OrderId,
					Node = "fo-cons-invoice",
					Edge = "e-6",
					Service = "Frontoffice",
					Status = ConfirmOrderLiveFlowPathStatus.Error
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
			_logger.LogInformation(
				"Processing installment {InstallmentCode} for Order {OrderNumber}. Skipping status change as it is not the first installment.",
				context.Message.InstallmentCode,
				order.OrderNumber);
		}

		var payment = await _dbContext.Payment
			.Include(x => x.Installments)
			.FirstOrDefaultAsync(x => x.OrderId == order.Id);

		if (payment is null)
		{
			var errorMsg = $"CRITICAL: Payment record missing for Order {order.OrderNumber} (ID: {order.Id}).";
			_logger.LogError(errorMsg);

			#region Draw Diagram Logic
			if (drawingDiagram)
			{
				await context.Publish(new ConfirmOrderFlowPath
				{
					OrderId = context.Message.OrderId,
					Node = "fo-cons-invoice",
					Edge = "e-6",
					Service = "Frontoffice",
					Status = ConfirmOrderLiveFlowPathStatus.Error
				});
			}
			#endregion

			return;
		}

		if (string.IsNullOrEmpty(context.Message.InstallmentCode))
			payment.SetInvoiceUrl(context.Message.InvoiceUrl);
		else
			payment.SetInvoiceUrl(context.Message.InstallmentCode, context.Message.InvoiceUrl);

		#region Draw Diagram Logic
		if (drawingDiagram)
		{
			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "db-frontoffice",
				Edge = "e-7",
				Service = "Frontoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Active
			});
		}
		#endregion

		await _dbContext.SaveChangesAsync();

		#region Draw Diagram Logic
		if (drawingDiagram)
		{
			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "db-frontoffice",
				Edge = "e-7",
				Service = "Frontoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Completed
			});

			await context.Publish(new ConfirmOrderFlowPath
			{
				OrderId = context.Message.OrderId,
				Node = "fo-cons-invoice",
				Edge = "e-6",
				Service = "Frontoffice",
				Status = ConfirmOrderLiveFlowPathStatus.Completed
			});
		}
		#endregion

		_logger.LogInformation(
			"{Event} processed successfully. Order {OrderNumber} confirmed for user {User}.",
			nameof(InvoiceSentIntegrationEvent),
			order.OrderNumber,
			order.User?.Name);
	}
}
