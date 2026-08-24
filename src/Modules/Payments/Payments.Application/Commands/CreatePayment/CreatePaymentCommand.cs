using MediatR;

namespace Payments.Application.Commands.CreatePayment;

public sealed record CreatePaymentCommand(
    Guid UserId,
    Guid BookingId,
    string IdempotencyKey,
    string Outcome) : IRequest<CreatePaymentResponse>;

public sealed record CreatePaymentResponse(
    Guid PaymentId,
    Guid BookingId,
    decimal Amount,
    string Status,
    string ProviderReference,
    string? FailureReason,
    bool IsReplayed);
