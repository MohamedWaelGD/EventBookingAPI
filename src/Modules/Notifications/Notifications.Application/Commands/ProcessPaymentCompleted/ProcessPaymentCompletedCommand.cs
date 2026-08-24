using EventApp.Contracts.Modules.Payments;
using MediatR;

namespace Notifications.Application.Commands.ProcessPaymentCompleted;

public record ProcessPaymentCompletedCommand(
    PaymentCompletedIntegrationEvent PaymentEvent) : IRequest;
