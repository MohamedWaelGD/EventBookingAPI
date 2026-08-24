namespace EventApp.SharedKernel;

public interface IOutboxMessage
{
    Guid Id { get; }
    string EventType { get; }
    string RoutingKey { get; }
    string Payload { get; }
    Guid MessageId { get; }
    Guid? CorrelationId { get; }
    int Attempts { get; }

    void ClaimLease(Guid leaseToken, TimeSpan leaseDuration);
    void MarkPublished();
    void MarkFailed(string error, int maxAttempts, TimeSpan baseDelay);
    void ReleaseLease();
}
