using FluentValidation;

namespace Events.Application.Commands.CreateEvent;

public class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        RuleFor(x => x.VenueId)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(2000);

        RuleFor(x => x.StartsAt)
            .NotEmpty();

        RuleFor(x => x.BookingClosesAt)
            .NotEmpty();

        RuleFor(x => x)
            .Must(e => e.BookingClosesAt < e.StartsAt)
            .WithMessage("Booking close time must be before the event start time.");
    }
}
