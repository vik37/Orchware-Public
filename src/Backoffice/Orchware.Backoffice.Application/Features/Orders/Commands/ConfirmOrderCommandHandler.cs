using MediatR;
using Orchware.Backoffice.Application.Features.Shared.CustomExceptions;
using Orchware.Backoffice.Domain.Entities.Orders;
using Orchware.Backoffice.Domain.Entities.Proccessing;
using Orchware.Backoffice.Domain.Enums;
using Orchware.Backoffice.Domain.Primitives;

namespace Orchware.Backoffice.Application.Features.Orders.Commands;

public record ConfirmOrderCommand(Guid OrderId) : IRequest<Unit>;

public class ConfirmOrderCommandHandler : IRequestHandler<ConfirmOrderCommand, Unit>
{
	private readonly IOrderRepository _orderRepository;
	private readonly IBilingTaskRepository _bilingTaskRepository;
	private readonly ITelemetryEventPublisher _telemetryEventPublicher;

	public ConfirmOrderCommandHandler(IOrderRepository orderRepository, IBilingTaskRepository bilingTaskRepository, 
		ITelemetryEventPublisher telemetryEventPublisher)
	{
		_orderRepository = orderRepository;
		_bilingTaskRepository = bilingTaskRepository;
		_telemetryEventPublicher = telemetryEventPublisher;
	}

	public async Task<Unit> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken)
	{
		#region Draw Diagram Logic - Active
		await _telemetryEventPublicher.Pusblish(request.OrderId.ToString(), "handler-confirm", "e-1", ConfirmOrderFlowDiagramPathStatus.Active);
		#endregion

		try
		{
			if (cancellationToken.IsCancellationRequested)
				throw new OperationCanceledException();

			await _orderRepository.UnitOfWork.ExecuteAsync(async () =>
			{
				var order = await _orderRepository.GetByIdAsync(request.OrderId);

				if (order is null)
					throw new NotFoundException($"Invalid OrderID - Order was not found.");

				var orderHasRegisteredBiling = await _bilingTaskRepository.CheckIfOrderAllreadyRegistered(order.Id);

				if (orderHasRegisteredBiling)
					throw new Exception($"Order with number '{order.OrderNumber}' has allready registered Biling Process");

				if (order.Status == OrderStatus.Confirmed)
					return;

				#region Draw Diagram Logic - Active
				await _telemetryEventPublicher.Pusblish(order.Id.ToString(), "db-backoffice", "e-2", ConfirmOrderFlowDiagramPathStatus.Active);
				#endregion

				order.SetStatus(OrderStatus.Confirmed);
				await _orderRepository.UpdateAsync(order);

				var installment = order.PaymentInfo.Installments?.FirstOrDefault();

				var billingTask = new BillingTask(
					order.Id,
					order.PaymentInfo.WillBePaidInFull,
					installment?.Id,
					order.PaymentInfo.NumberOfInstallments);

				await _bilingTaskRepository.AddBillingTask(billingTask, false);

				#region Draw Diagram Logic - Completed
				await _telemetryEventPublicher.Pusblish(order.Id.ToString(), "db-backoffice", "e-2", ConfirmOrderFlowDiagramPathStatus.Completed);
				#endregion

			}, cancellationToken);

			#region Draw Diagram Logic - Completed
			await _telemetryEventPublicher.Pusblish(
				request.OrderId.ToString(),
				"handler-confirm",
				"e-1",
				ConfirmOrderFlowDiagramPathStatus.Completed);
			#endregion

			return Unit.Value;
		}
		catch (Exception)
		{
			#region Draw Diagram Logic - Error
			await _telemetryEventPublicher.Pusblish(
				request.OrderId.ToString(),
				"handler-confirm",
				null,
				ConfirmOrderFlowDiagramPathStatus.Error);

			await _telemetryEventPublicher.Pusblish(
				request.OrderId.ToString(),
				"err-flow",
				null,
				ConfirmOrderFlowDiagramPathStatus.Error);
			#endregion

			throw;
		}
	}
}
