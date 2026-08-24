using EventApp.Contracts.Modules.Payments;
using MediatR;

namespace Bookings.Application.Commands.ProcessPaymentCompleted;

public record ProcessPaymentCompletedCommand(
    PaymentCompletedIntegrationEvent PaymentEvent) : IRequest;
