namespace Payments.Application.Abstractions;

public interface IMockPaymentProvider
{
    Task<MockPaymentResult> ProcessAsync(MockPaymentRequest request, CancellationToken ct = default);
}

public sealed record MockPaymentRequest(
    Guid PaymentId,
    Guid BookingId,
    decimal Amount,
    string Outcome);

public sealed record MockPaymentResult(
    bool Success,
    string ProviderReference,
    string? FailureReason);
