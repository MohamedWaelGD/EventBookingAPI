using FluentValidation;

namespace Bookings.Application.Queries.GetBooking;

public class GetBookingQueryValidator : AbstractValidator<GetBookingQuery>
{
    public GetBookingQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.BookingId)
            .NotEmpty();
    }
}
