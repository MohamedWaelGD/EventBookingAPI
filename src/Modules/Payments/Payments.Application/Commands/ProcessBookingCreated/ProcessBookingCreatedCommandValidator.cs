using FluentValidation;

namespace Payments.Application.Commands.ProcessBookingCreated;

public class ProcessBookingCreatedCommandValidator : AbstractValidator<ProcessBookingCreatedCommand>
{
    public ProcessBookingCreatedCommandValidator()
    {
        RuleFor(x => x.BookingEvent.BookingId)
            .NotEmpty();

        RuleFor(x => x.BookingEvent.UserId)
            .NotEmpty();

        RuleFor(x => x.BookingEvent.EventId)
            .NotEmpty();

        RuleFor(x => x.BookingEvent.TotalAmount)
            .GreaterThanOrEqualTo(0);
    }
}
