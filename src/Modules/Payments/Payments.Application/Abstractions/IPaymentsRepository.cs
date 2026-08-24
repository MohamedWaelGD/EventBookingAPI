using Payments.Domain.Entities;

namespace Payments.Application.Abstractions;

public interface IPaymentsRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
    void Add(Payment payment);
}
