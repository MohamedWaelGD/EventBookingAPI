using System.Security.Claims;
using Bookings.Application.Commands.CancelBooking;
using Bookings.Application.Commands.CreateBooking;
using Bookings.Application.DTOs;
using Bookings.Application.Queries.GetAvailableSeats;
using Bookings.Application.Queries.GetBooking;
using Bookings.Application.Queries.GetMyBookings;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Endpoints;

public static class BookingEndpoints
{
    public static WebApplication MapBookingEndpoints(this WebApplication app)
    {
        var seatsGroup = app.MapGroup("/api/events/{eventId:guid}/seats")
            .WithTags("Booking Seats");

        seatsGroup.MapGet("/availability", async (
            Guid eventId,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(new GetAvailableSeatsQuery(eventId));
            return Results.Ok(result);
        })
        .WithName("GetAvailableSeats")
        .AllowAnonymous()
        .WithSummary("Get available seats for an event")
        .WithDescription("Returns all seats with their availability status. Available and expired-held seats are shown as available.")
        .Produces<GetAvailableSeatsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        var bookingsGroup = app.MapGroup("/api/bookings")
            .WithTags("Bookings")
            .RequireAuthorization();

        bookingsGroup.MapPost("/", async (
            HttpContext http,
            [FromBody] CreateBookingRequest request,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var command = new CreateBookingCommand(
                userId.Value,
                request.EventId,
                request.EventSeatIds);

            var result = await sender.Send(command);
            return Results.Created($"/api/bookings/{result.BookingId}", result);
        })
        .WithName("CreateBooking")
        .WithSummary("Create a new booking")
        .WithDescription("Reserves one or more available seats for an event. Reserves all seats atomically; returns 409 if any seat is unavailable.")
        .Produces<CreateBookingResponse>(StatusCodes.Status201Created)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        bookingsGroup.MapGet("/", async (
            HttpContext http,
            [FromQuery] int page,
            [FromQuery] int pageSize,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var query = new GetMyBookingsQuery(
                userId.Value,
                page > 0 ? page : 1,
                pageSize > 0 ? pageSize : 20);

            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .WithName("GetMyBookings")
        .WithSummary("Get current user bookings")
        .WithDescription("Returns a paginated list of the currently authenticated user's bookings.")
        .Produces<GetMyBookingsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        bookingsGroup.MapGet("/{bookingId:guid}", async (
            HttpContext http,
            Guid bookingId,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var booking = await sender.Send(new GetBookingQuery(userId.Value, bookingId));
            return booking is not null ? Results.Ok(booking) : Results.NotFound();
        })
        .WithName("GetBooking")
        .WithSummary("Get booking detail")
        .WithDescription("Returns the details of a specific booking owned by the currently authenticated user.")
        .Produces<BookingDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        bookingsGroup.MapPost("/{bookingId:guid}/cancel", async (
            HttpContext http,
            Guid bookingId,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new CancelBookingCommand(userId.Value, bookingId));
            return Results.Ok(result);
        })
        .WithName("CancelBooking")
        .WithSummary("Cancel a pending booking")
        .WithDescription("Cancels a pending booking that has not yet expired, releasing its held seats.")
        .Produces<CancelBookingResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private static Guid? GetUserId(HttpContext http)
    {
        var sub = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? http.User.FindFirstValue("sub");
        return sub is not null ? Guid.Parse(sub) : null;
    }
}

public record CreateBookingRequest(
    Guid EventId,
    IReadOnlyList<Guid> EventSeatIds);
