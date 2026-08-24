using EventApp.Contracts.Modules.Bookings;
using MediatR;

namespace Payments.Application.Commands.ProcessBookingCreated;

public record ProcessBookingCreatedCommand(
    BookingCreatedIntegrationEvent BookingEvent) : IRequest;
