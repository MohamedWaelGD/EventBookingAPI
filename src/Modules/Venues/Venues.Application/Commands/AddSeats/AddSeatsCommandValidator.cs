using FluentValidation;

namespace Venues.Application.Commands.AddSeats;

public class AddSeatsCommandValidator : AbstractValidator<AddSeatsCommand>
{
    public AddSeatsCommandValidator()
    {
        RuleFor(x => x.VenueId)
            .NotEmpty();

        RuleFor(x => x.Seats)
            .NotEmpty()
            .Must(s => s.Count <= 5000)
            .WithMessage("Cannot add more than 5000 seats at once.");

        RuleForEach(x => x.Seats).ChildRules(seat =>
        {
            seat.RuleFor(s => s.Section)
                .NotEmpty()
                .MaximumLength(100);

            seat.RuleFor(s => s.Row)
                .NotEmpty()
                .MaximumLength(20);

            seat.RuleFor(s => s.Number)
                .NotEmpty()
                .MaximumLength(20);

            seat.RuleFor(s => s.Category)
                .NotEmpty()
                .MaximumLength(50);
        });
    }
}
