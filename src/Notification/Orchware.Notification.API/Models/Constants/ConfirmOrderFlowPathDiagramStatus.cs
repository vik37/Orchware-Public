namespace Orchware.Notification.API.Models.Constants;

public sealed class ConfirmOrderFlowPathDiagramStatus : IEquatable<ConfirmOrderFlowPathDiagramStatus>
{
	public static readonly ConfirmOrderFlowPathDiagramStatus Active = new(1, "Active");
	public static readonly ConfirmOrderFlowPathDiagramStatus Completed = new(2, "Completed");
	public static readonly ConfirmOrderFlowPathDiagramStatus Error = new(3, "Error");

	public string Value { get; }
	public int Id { get; }

	private ConfirmOrderFlowPathDiagramStatus(int id, string value)
	{
		Id = id;
		Value = value;
	}

	public static implicit operator string(ConfirmOrderFlowPathDiagramStatus status) => status.Value;

	public override string ToString() => Value;

	public bool Equals(ConfirmOrderFlowPathDiagramStatus? other) =>
		other is not null && StringComparer.Ordinal.Equals(Value, other.Value);

	public override bool Equals(object? obj) => obj is ConfirmOrderFlowPathDiagramStatus other && Equals(other);

	public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

	public static bool operator ==(ConfirmOrderFlowPathDiagramStatus? left, ConfirmOrderFlowPathDiagramStatus? right) =>
		Equals(left, right);

	public static bool operator !=(ConfirmOrderFlowPathDiagramStatus? left, ConfirmOrderFlowPathDiagramStatus? right) =>
		!Equals(left, right);

	public static ConfirmOrderFlowPathDiagramStatus FromId(int id) => id switch
	{
		1 => Active,
		2 => Completed,
		3 => Error,
		_ => throw new ArgumentOutOfRangeException(nameof(id), $"Unknown status id: {id}")
	};
}
