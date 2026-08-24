using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.Commands.MarkNotificationAsRead;
using Notifications.Application.Queries.GetMyNotifications;

namespace Notifications.Api.Endpoints;

public static class NotificationEndpoints
{
    public static WebApplication MapNotificationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/notifications")
            .WithTags("Notifications")
            .RequireAuthorization();

        group.MapGet("/", async (
            HttpContext http,
            [FromServices] ISender sender,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var query = new GetMyNotificationsQuery(userId.Value, page, pageSize);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .WithName("GetMyNotifications")
        .WithSummary("List my notifications")
        .WithDescription("Returns paginated notifications for the authenticated user, with unread count. Results are ordered by creation date descending.")
        .Produces<GetMyNotificationsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:guid}/read", async (
            HttpContext http,
            Guid id,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var command = new MarkNotificationAsReadCommand(userId.Value, id);
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("MarkNotificationAsRead")
        .WithSummary("Mark a notification as read")
        .WithDescription("Marks a specific notification as read for the authenticated user. Idempotent: marking an already-read notification returns the same result. Rejects access to notifications belonging to other users.")
        .Produces<MarkNotificationAsReadResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest);

        return app;
    }

    private static Guid? GetUserId(HttpContext http)
    {
        var sub = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? http.User.FindFirstValue("sub");
        return sub is not null ? Guid.Parse(sub) : null;
    }
}
