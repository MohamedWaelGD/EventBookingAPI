namespace EventApp.Contracts.Messaging;

public interface IMessageConsumer<in T> where T : class
{
    Task ConsumeAsync(T message, CancellationToken ct = default);
}
