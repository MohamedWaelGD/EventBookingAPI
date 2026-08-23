using FluentValidation;

namespace Venues.Application.Commands.UpdateSeat;

public class UpdateSeatCommandValidator : AbstractValidator<UpdateSeatCommand>
{
    public UpdateSeatCommandValidator()
    {
        RuleFor(x => x.VenueId)
            .NotEmpty();

        RuleFor(x => x.SeatId)
            .NotEmpty();

        RuleFor(x => x.Section)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Row)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.Number)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(50);
    }
}
