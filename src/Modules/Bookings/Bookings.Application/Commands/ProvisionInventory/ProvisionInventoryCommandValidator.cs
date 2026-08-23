using FluentValidation;

namespace Bookings.Application.Commands.ProvisionInventory;

public class ProvisionInventoryCommandValidator : AbstractValidator<ProvisionInventoryCommand>
{
    public ProvisionInventoryCommandValidator()
    {
        RuleFor(x => x.EventId)
            .NotEmpty();

        RuleFor(x => x.VenueId)
            .NotEmpty();

        RuleFor(x => x.Seats)
            .NotEmpty()
            .WithMessage("At least one seat must be provided.");

        RuleForEach(x => x.Seats).ChildRules(seat =>
        {
            seat.RuleFor(s => s.SeatId)
                .NotEmpty();

            seat.RuleFor(s => s.Price)
                .GreaterThan(0m)
                .WithMessage("Price must be greater than zero.");
        });

        RuleFor(x => x.Seats.Select(s => s.SeatId).Distinct().Count())
            .Equal(x => x.Seats.Count)
            .WithMessage("Duplicate seat IDs are not allowed.");
    }
}
