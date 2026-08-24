using EventApp.Contracts.Modules.Bookings;
using MediatR;

namespace Notifications.Application.Commands.ProcessBookingCancelled;

public record ProcessBookingCancelledCommand(
    BookingCancelledIntegrationEvent BookingCancelledEvent) : IRequest;
