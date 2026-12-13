using MassTransit;

namespace IntegrationEvents.TelemetryEvents;

[EntityName("order-flow-telemetry")]
public record ConfirmOrderFlowPath
{
	public string OrderId { get; init; } = string.Empty;
	public string Node { get; init; } = string.Empty;
	public string? Edge { get; init; }
	public ConfirmOrderLiveFlowPathStatus Status { get; init; } = ConfirmOrderLiveFlowPathStatus.Active;
	public string Service { get; init; } = string.Empty;
}

public enum ConfirmOrderLiveFlowPathStatus
{
	Active = 1,
	Completed = 2,
	Error = 3
}
