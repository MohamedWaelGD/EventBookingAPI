using FluentValidation;

namespace Payments.Application.Commands.CreatePayment;

public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.BookingId)
            .NotEmpty();

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Outcome)
            .NotEmpty()
            .Must(o => o.Equals("Succeed", StringComparison.OrdinalIgnoreCase)
                    || o.Equals("Fail", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Outcome must be 'Succeed' or 'Fail'.");
    }
}
