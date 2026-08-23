using MediatR;

namespace Bookings.Application.Commands.ProvisionInventory;

public record ProvisionInventoryCommand(
    Guid EventId,
    Guid VenueId,
    IReadOnlyList<SeatPriceInput> Seats) : IRequest<ProvisionInventoryResponse>;

public record SeatPriceInput(Guid SeatId, decimal Price);

public record ProvisionInventoryResponse(int SeatsCreated);
