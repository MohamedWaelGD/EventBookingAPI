using Events.Application.DTOs;
using Events.Application.Queries.SearchPublishedEvents;
using Events.Infrastructure.Persistence.Queries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Events.Application.Commands.CancelEvent;
using Events.Application.Commands.CreateEvent;
using Events.Application.Commands.DeleteEvent;
using Events.Application.Commands.PublishEvent;
using Events.Application.Commands.UpdateEvent;

namespace Events.Api.Endpoints;

public static class EventEndpoints
{
    public static WebApplication MapEventEndpoints(this WebApplication app)
    {
        var publicGroup = app.MapGroup("/api/events")
            .WithTags("Events");

        publicGroup.MapGet("/", async (
            [AsParameters] SearchPublishedEventsRequest request,
            EventSearchService searchService,
            CancellationToken ct) =>
        {
            var sortBy = request.SortBy ?? "startsAt";
            var sortOrder = request.SortOrder ?? "asc";

            var result = await searchService.SearchPublishedEventsAsync(
                request.Search,
                request.VenueId,
                request.StartsFrom,
                request.StartsTo,
                sortBy,
                sortOrder,
                request.Page,
                request.PageSize,
                ct);

            return Results.Ok(result);
        })
        .WithName("SearchPublishedEvents")
        .WithSummary("Search published events")
        .WithDescription("Returns published events with optional search, filtering, and sorting. Public endpoint.")
        .Produces<EventSearchResult>(StatusCodes.Status200OK);

        publicGroup.MapGet("/{eventId:guid}", async (
            Guid eventId,
            EventSearchService searchService,
            CancellationToken ct) =>
        {
            var result = await searchService.GetEventDetailAsync(eventId, ct);
            return result is not null ? Results.Ok(result) : Results.NotFound();
        })
        .WithName("GetPublishedEventDetail")
        .WithSummary("Get event details")
        .WithDescription("Returns published event details. Public endpoint.")
        .Produces<EventDetailDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        var adminGroup = app.MapGroup("/api/events")
            .WithTags("Events")
            .RequireAuthorization("AdminOnly");

        adminGroup.MapPost("/", async (
            [FromBody] CreateEventRequest request,
            [FromServices] ISender sender) =>
        {
            var command = new CreateEventCommand(
                request.VenueId, request.Name, request.Description, request.StartsAt, request.BookingClosesAt);
            var result = await sender.Send(command);
            return Results.Created($"/api/events/{result.Id}", result);
        })
        .WithName("CreateEvent")
        .WithSummary("Create a new event")
        .WithDescription("Creates a new event in draft status. The venue must exist. Admin only.")
        .Produces<CreateEventResponse>(StatusCodes.Status201Created)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        adminGroup.MapGet("/admin/{eventId:guid}", async (
            Guid eventId,
            EventSearchService searchService,
            CancellationToken ct) =>
        {
            var result = await searchService.GetEventAdminDetailAsync(eventId, ct);
            return result is not null ? Results.Ok(result) : Results.NotFound();
        })
        .WithName("GetEventAdminDetail")
        .WithSummary("Get event admin details")
        .WithDescription("Returns full event details including timestamps. Admin only.")
        .Produces<EventAdminDetailDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        adminGroup.MapPut("/{eventId:guid}", async (
            Guid eventId,
            [FromBody] UpdateEventRequest request,
            [FromServices] ISender sender) =>
        {
            var command = new UpdateEventCommand(
                eventId, request.Name, request.Description, request.StartsAt, request.BookingClosesAt);
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("UpdateEvent")
        .WithSummary("Update an event")
        .WithDescription("Updates event details. Only draft events can be updated. Admin only.")
        .Produces<UpdateEventResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        adminGroup.MapPost("/{eventId:guid}/publish", async (
            Guid eventId,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(new PublishEventCommand(eventId));
            return Results.Ok(result);
        })
        .WithName("PublishEvent")
        .WithSummary("Publish an event")
        .WithDescription("Publishes a draft event. The event must have a future start time, a booking close time before the start, and configured seats. Admin only.")
        .Produces<PublishEventResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        adminGroup.MapPost("/{eventId:guid}/cancel", async (
            Guid eventId,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(new CancelEventCommand(eventId));
            return Results.Ok(result);
        })
        .WithName("CancelEvent")
        .WithSummary("Cancel an event")
        .WithDescription("Cancels an event. A completed event cannot be cancelled. Admin only.")
        .Produces<CancelEventResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        adminGroup.MapDelete("/{eventId:guid}", async (
            Guid eventId,
            [FromServices] ISender sender) =>
        {
            await sender.Send(new DeleteEventCommand(eventId));
            return Results.NoContent();
        })
        .WithName("DeleteEvent")
        .WithSummary("Delete an event")
        .WithDescription("Deletes a draft event. The event must have no existing bookings. Admin only.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}

public record SearchPublishedEventsRequest
{
    public string? Search { get; init; }
    public Guid? VenueId { get; init; }
    public DateTimeOffset? StartsFrom { get; init; }
    public DateTimeOffset? StartsTo { get; init; }
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record CreateEventRequest(Guid VenueId, string Name, string Description, DateTimeOffset StartsAt, DateTimeOffset BookingClosesAt);
public record UpdateEventRequest(string Name, string Description, DateTimeOffset StartsAt, DateTimeOffset BookingClosesAt);
