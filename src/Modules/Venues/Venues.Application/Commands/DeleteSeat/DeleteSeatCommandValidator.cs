using FluentValidation;

namespace Venues.Application.Commands.DeleteSeat;

public class DeleteSeatCommandValidator : AbstractValidator<DeleteSeatCommand>
{
    public DeleteSeatCommandValidator()
    {
        RuleFor(x => x.VenueId)
            .NotEmpty();

        RuleFor(x => x.SeatId)
            .NotEmpty();
    }
}
