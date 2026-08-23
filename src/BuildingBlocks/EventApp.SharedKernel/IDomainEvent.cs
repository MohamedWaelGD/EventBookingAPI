using MediatR;

namespace EventApp.SharedKernel;

public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}
