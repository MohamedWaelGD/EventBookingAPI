using EventApp.SharedKernel;

namespace Bookings.Domain.Entities;

public class OutboxMessage : Entity<Guid>, IOutboxMessage
{
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public string RoutingKey { get; private set; } = string.Empty;
    public Guid MessageId { get; private set; }
    public Guid? CorrelationId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public Guid? LeaseToken { get; private set; }
    public DateTime? LeaseExpiresAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? LastError { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(
        Guid id,
        string eventType,
        string routingKey,
        string payload,
        Guid messageId,
        Guid? correlationId,
        DateTime occurredAt)
    {
        return new OutboxMessage
        {
            Id = id,
            EventType = eventType,
            RoutingKey = routingKey,
            Payload = payload,
            MessageId = messageId,
            CorrelationId = correlationId,
            OccurredAt = occurredAt,
            NextAttemptAt = occurredAt
        };
    }

    public void ClaimLease(Guid leaseToken, TimeSpan leaseDuration)
    {
        LeaseToken = leaseToken;
        LeaseExpiresAt = DateTime.UtcNow.Add(leaseDuration);
    }

    public void MarkPublished()
    {
        ProcessedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string error, int maxAttempts, TimeSpan baseDelay)
    {
        LastError = error;
        Attempts++;
        LeaseToken = null;
        LeaseExpiresAt = null;

        if (Attempts >= maxAttempts)
            return;

        var delay = TimeSpan.FromTicks(baseDelay.Ticks * (1L << (Attempts - 1)));
        var maxDelay = TimeSpan.FromMinutes(10);
        NextAttemptAt = DateTime.UtcNow.Add(delay > maxDelay ? maxDelay : delay);
    }

    public void ReleaseLease()
    {
        LeaseToken = null;
        LeaseExpiresAt = null;
    }
}
