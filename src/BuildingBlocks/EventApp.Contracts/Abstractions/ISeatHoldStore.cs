namespace EventApp.Contracts.Abstractions;

public interface ISeatHoldStore
{
    Task<SeatHoldResult> TryAcquireMultipleHoldAsync(
        Guid eventId,
        IReadOnlyList<Guid> eventSeatIds,
        Guid bookingId,
        TimeSpan ttl,
        CancellationToken ct = default);

    Task ReleaseAllHoldAsync(
        Guid eventId,
        IReadOnlyList<Guid> eventSeatIds,
        Guid bookingId,
        CancellationToken ct = default);
}

public sealed class SeatHoldResult
{
    public bool Success { get; init; }
    public int AcquiredCount { get; init; }
    public IReadOnlyList<Guid> AlreadyHeldSeatIds { get; init; } = [];
}
