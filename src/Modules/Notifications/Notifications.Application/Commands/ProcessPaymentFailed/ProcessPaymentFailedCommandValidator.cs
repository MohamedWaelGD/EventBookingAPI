using FluentValidation;

namespace Notifications.Application.Commands.ProcessPaymentFailed;

public class ProcessPaymentFailedCommandValidator : AbstractValidator<ProcessPaymentFailedCommand>
{
    public ProcessPaymentFailedCommandValidator()
    {
        RuleFor(x => x.PaymentFailedEvent.BookingId)
            .NotEmpty();

        RuleFor(x => x.PaymentFailedEvent.UserId)
            .NotEmpty();

        RuleFor(x => x.PaymentFailedEvent.PaymentId)
            .NotEmpty();
    }
}
