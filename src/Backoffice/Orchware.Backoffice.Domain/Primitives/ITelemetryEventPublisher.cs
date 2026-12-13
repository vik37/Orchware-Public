using Orchware.Backoffice.Domain.Enums;

namespace Orchware.Backoffice.Domain.Primitives;

public interface ITelemetryEventPublisher
{
	Task Pusblish(string orderId, string node, string? edge, ConfirmOrderFlowDiagramPathStatus status = ConfirmOrderFlowDiagramPathStatus.Active);
}
