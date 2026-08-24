using FluentValidation;

namespace Bookings.Application.Commands.CreateBooking;

public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.EventId)
            .NotEmpty();

        RuleFor(x => x.EventSeatIds)
            .NotEmpty()
            .WithMessage("At least one seat must be provided.");

        RuleForEach(x => x.EventSeatIds)
            .NotEmpty()
            .WithMessage("Event seat ID must not be empty.");

        RuleFor(x => x.EventSeatIds.Distinct().Count())
            .Equal(x => x.EventSeatIds.Count)
            .WithMessage("Duplicate seat IDs are not allowed.");
    }
}
