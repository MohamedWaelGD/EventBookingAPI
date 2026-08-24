using FluentValidation;

namespace Bookings.Application.Queries.GetAvailableSeats;

public class GetAvailableSeatsQueryValidator : AbstractValidator<GetAvailableSeatsQuery>
{
    public GetAvailableSeatsQueryValidator()
    {
        RuleFor(x => x.EventId)
            .NotEmpty();
    }
}
