using Orchware.Notification.API.Models;
using Orchware.Notification.API.Models.Constants;

namespace Orchware.Notification.API.Abstraction;

public interface IOrderTelemetryFlowService
{
	Task Send(ConfirmOrderFlowPathDiagram confirmOrderFlowPath, ConfirmOrderFlowPathDiagramStatus status);
}
