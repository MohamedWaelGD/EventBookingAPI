using Payments.Application.Abstractions;
using Payments.Domain.Entities;

namespace Payments.Infrastructure.Persistence;

public class MockPaymentProvider : IMockPaymentProvider
{
    public Task<MockPaymentResult> ProcessAsync(
        MockPaymentRequest request, CancellationToken ct = default)
    {
        var providerRef = $"SIM-{request.PaymentId.ToString("N")[..8].ToUpperInvariant()}";

        if (string.Equals(request.Outcome, "Fail", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new MockPaymentResult(
                false,
                providerRef,
                "Simulated payment failure"));
        }

        return Task.FromResult(new MockPaymentResult(
            true,
            providerRef,
            null));
    }
}
