using EventApp.Contracts.Modules.Payments;
using MediatR;

namespace Notifications.Application.Commands.ProcessPaymentFailed;

public record ProcessPaymentFailedCommand(
    PaymentFailedIntegrationEvent PaymentFailedEvent) : IRequest;
