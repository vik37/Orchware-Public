namespace Orchware.Notification.API.Models;

public class ConfirmOrderFlowPathDiagram
{
	public string OrderId { get; set; } = string.Empty;
	public string Node { get; set; } = string.Empty;
	public string? Edge { get; set; }
	public string Status { get; set; } = string.Empty;
	public string Service { get; set; } = string.Empty;
}
