using EventApp.SharedKernel;

namespace Bookings.Domain.Entities;

public class OutboxMessage : Entity<Guid>
{
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(
        Guid id,
        string type,
        string payload,
        DateTime occurredAt)
    {
        return new OutboxMessage
        {
            Id = id,
            Type = type,
            Payload = payload,
            OccurredAt = occurredAt
        };
    }

    public void MarkProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string error)
    {
        Error = error;
        RetryCount++;
    }
}
