using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Payments.Application.Commands.CreatePayment;

namespace Payments.Api.Endpoints;

public static class PaymentEndpoints
{
    public static WebApplication MapPaymentEndpoints(this WebApplication app)
    {
        var paymentsGroup = app.MapGroup("/api/payments")
            .WithTags("Payments")
            .RequireAuthorization();

        paymentsGroup.MapPost("/", async (
            HttpContext http,
            [FromBody] CreatePaymentRequest request,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var idempotencyKey = request.IdempotencyKey
                ?? http.Request.Headers["Idempotency-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                return Results.BadRequest(new ProblemDetails
                {
                    Title = "Validation failed",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "IdempotencyKey is required (in body or Idempotency-Key header)."
                });
            }

            var command = new CreatePaymentCommand(
                userId.Value,
                request.BookingId,
                idempotencyKey,
                request.Outcome);

            var result = await sender.Send(command);

            return result.IsReplayed
                ? Results.Ok(result)
                : Results.Created($"/api/payments/{result.PaymentId}", result);
        })
        .WithName("CreatePayment")
        .WithSummary("Create a payment attempt for a booking")
        .WithDescription("Processes a payment for a pending booking. Use Idempotency-Key header or the IdempotencyKey body field for idempotent requests. The booking must be owned by the authenticated user, pending, and within its reservation window. Replaying the same idempotency key returns the original result without calling the provider again. Failed attempts do not release seats; the user can retry until the reservation expires.")
        .Produces<CreatePaymentResponse>(StatusCodes.Status201Created)
        .Produces<CreatePaymentResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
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

public sealed record CreatePaymentRequest(
    Guid BookingId,
    string? IdempotencyKey,
    string Outcome);
