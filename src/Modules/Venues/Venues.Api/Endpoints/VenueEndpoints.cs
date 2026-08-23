using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Venues.Application.Commands.AddSeats;
using Venues.Application.Commands.CreateVenue;
using Venues.Application.Commands.DeleteSeat;
using Venues.Application.Commands.UpdateSeat;
using Venues.Application.Commands.UpdateVenue;
using Venues.Application.DTOs;
using Venues.Application.Queries.GetVenue;
using Venues.Application.Queries.ListSeats;
using Venues.Application.Queries.ListVenues;

namespace Venues.Api.Endpoints;

public static class VenueEndpoints
{
    public static WebApplication MapVenueEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/venues")
            .WithTags("Venues")
            .RequireAuthorization();

        group.MapPost("/", async (
            [FromBody] CreateVenueRequest request,
            [FromServices] ISender sender) =>
        {
            var command = new CreateVenueCommand(request.Name, request.Address);
            var result = await sender.Send(command);
            return Results.Created($"/api/venues/{result.Id}", result);
        })
        .WithName("CreateVenue")
        .RequireAuthorization("AdminOnly")
        .WithSummary("Create a new venue")
        .WithDescription("Creates a new venue with a name and address. Admin only.")
        .Produces<CreateVenueResponse>(StatusCodes.Status201Created)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
            [AsParameters] ListVenuesRequest request,
            [FromServices] ISender sender) =>
        {
            var query = new ListVenuesQuery(request.Search, request.Page, request.PageSize);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .WithName("ListVenues")
        .WithSummary("List venues")
        .WithDescription("Returns a paginated list of venues. Supports search by name or address.")
        .Produces<PagedResult<VenueDto>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/{venueId:guid}", async (
            Guid venueId,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(new GetVenueQuery(venueId));
            return result is not null ? Results.Ok(result) : Results.NotFound();
        })
        .WithName("GetVenue")
        .WithSummary("Get venue details")
        .WithDescription("Returns venue details including seat count.")
        .Produces<VenueDetailDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{venueId:guid}", async (
            Guid venueId,
            [FromBody] UpdateVenueRequest request,
            [FromServices] ISender sender) =>
        {
            var command = new UpdateVenueCommand(venueId, request.Name, request.Address);
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("UpdateVenue")
        .RequireAuthorization("AdminOnly")
        .WithSummary("Update a venue")
        .WithDescription("Updates venue name and address. Admin only.")
        .Produces<UpdateVenueResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{venueId:guid}/seats", async (
            Guid venueId,
            [AsParameters] ListSeatsRequest request,
            [FromServices] ISender sender) =>
        {
            var query = new ListSeatsQuery(venueId, request.Section, request.Category, request.Page, request.PageSize);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .WithName("ListSeats")
        .WithSummary("List venue seats")
        .WithDescription("Returns a paginated list of seats for a venue. Supports filtering by section and category.")
        .Produces<PagedResult<SeatDto>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/{venueId:guid}/seats", async (
            Guid venueId,
            [FromBody] AddSeatsRequest request,
            [FromServices] ISender sender) =>
        {
            var seats = request.Seats.Select(s => new SeatInput(s.Section, s.Row, s.Number, s.Category)).ToList();
            var command = new AddSeatsCommand(venueId, seats);
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("AddSeats")
        .RequireAuthorization("AdminOnly")
        .WithSummary("Add seats to a venue")
        .WithDescription("Bulk-add seats to a venue. Each seat must have a unique (Section, Row, Number) combination. Admin only.")
        .Produces<AddSeatsResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{venueId:guid}/seats/{seatId:guid}", async (
            Guid venueId,
            Guid seatId,
            [FromBody] UpdateSeatRequest request,
            [FromServices] ISender sender) =>
        {
            var command = new UpdateSeatCommand(venueId, seatId, request.Section, request.Row, request.Number, request.Category);
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("UpdateSeat")
        .RequireAuthorization("AdminOnly")
        .WithSummary("Update a seat")
        .WithDescription("Updates seat details. Admin only.")
        .Produces<UpdateSeatResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{venueId:guid}/seats/{seatId:guid}", async (
            Guid venueId,
            Guid seatId,
            [FromServices] ISender sender) =>
        {
            await sender.Send(new DeleteSeatCommand(venueId, seatId));
            return Results.NoContent();
        })
        .WithName("DeleteSeat")
        .RequireAuthorization("AdminOnly")
        .WithSummary("Delete a seat")
        .WithDescription("Deletes a seat from a venue. Admin only.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}

public record CreateVenueRequest(string Name, string Address);
public record UpdateVenueRequest(string Name, string Address);
public record AddSeatsRequest(IReadOnlyList<SeatInputRequest> Seats);
public record SeatInputRequest(string Section, string Row, string Number, string Category);
public record UpdateSeatRequest(string Section, string Row, string Number, string Category);

public record ListVenuesRequest
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record ListSeatsRequest
{
    public string? Section { get; init; }
    public string? Category { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 100;
}
