using FluentValidation;

namespace Notifications.Application.Commands.ProcessPaymentCompleted;

public class ProcessPaymentCompletedCommandValidator : AbstractValidator<ProcessPaymentCompletedCommand>
{
    public ProcessPaymentCompletedCommandValidator()
    {
        RuleFor(x => x.PaymentEvent.BookingId)
            .NotEmpty();

        RuleFor(x => x.PaymentEvent.UserId)
            .NotEmpty();

        RuleFor(x => x.PaymentEvent.PaymentId)
            .NotEmpty();
    }
}
