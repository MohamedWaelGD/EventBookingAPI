using EventApp.Contracts.Modules.Bookings;
using MediatR;

namespace Notifications.Application.Commands.ProcessBookingExpired;

public record ProcessBookingExpiredCommand(
    BookingExpiredIntegrationEvent BookingExpiredEvent) : IRequest;
