using Bookings.Application.Commands.ProvisionInventory;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Endpoints;

public static class BookingInventoryEndpoints
{
    public static WebApplication MapBookingInventoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/events/{eventId:guid}/inventory")
            .WithTags("Booking Inventory")
            .RequireAuthorization("AdminOnly");

        group.MapPut("/", async (
            Guid eventId,
            [FromBody] ProvisionInventoryRequest request,
            [FromServices] ISender sender) =>
        {
            var seats = request.Seats.Select(s => new SeatPriceInput(s.SeatId, s.Price)).ToList();
            var result = await sender.Send(new ProvisionInventoryCommand(eventId, request.VenueId, seats));
            return Results.Ok(result);
        })
        .WithName("ProvisionInventory")
        .WithSummary("Provision event seat inventory")
        .WithDescription("Creates EventSeat records for every seat in the venue. All venue seats must be included with a positive price. Can only be run on draft events. Admin only.")
        .Produces<ProvisionInventoryResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}

public record ProvisionInventoryRequest(Guid VenueId, IReadOnlyList<SeatPriceRequest> Seats);
public record SeatPriceRequest(Guid SeatId, decimal Price);
