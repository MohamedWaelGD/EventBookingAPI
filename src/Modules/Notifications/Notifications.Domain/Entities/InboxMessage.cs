using EventApp.SharedKernel;

namespace Notifications.Domain.Entities;

public class InboxMessage : Entity<Guid>
{
    public string ConsumerName { get; private set; } = string.Empty;
    public Guid MessageId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public DateTime ReceivedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private InboxMessage() { }

    public static InboxMessage Create(
        Guid id,
        string consumerName,
        Guid messageId,
        string eventType,
        DateTime receivedAt)
    {
        return new InboxMessage
        {
            Id = id,
            ConsumerName = consumerName,
            MessageId = messageId,
            EventType = eventType,
            ReceivedAt = receivedAt
        };
    }

    public void MarkProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
    }
}
