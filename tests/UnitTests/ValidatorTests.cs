using Events.Application.Commands.CreateEvent;
using Events.Application.Commands.UpdateEvent;
using FluentValidation;
using Venues.Application.Commands.AddSeats;
using Venues.Application.Commands.CreateVenue;
using Venues.Application.Commands.DeleteSeat;
using Venues.Application.Commands.UpdateSeat;
using Venues.Application.Commands.UpdateVenue;

namespace UnitTests;

public class CreateVenueCommandValidatorTests
{
    private readonly CreateVenueCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Name_Empty_Fails(string? name)
    {
        var result = _validator.Validate(new CreateVenueCommand(name!, "123 Main St"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateVenueCommand.Name));
    }

    [Fact]
    public void Name_ExceedsMaxLength_Fails()
    {
        var result = _validator.Validate(new CreateVenueCommand(new string('A', 201), "123 Main St"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateVenueCommand.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Address_Empty_Fails(string? address)
    {
        var result = _validator.Validate(new CreateVenueCommand("Venue", address!));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateVenueCommand.Address));
    }

    [Fact]
    public void Address_ExceedsMaxLength_Fails()
    {
        var result = _validator.Validate(new CreateVenueCommand("Venue", new string('A', 501)));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateVenueCommand.Address));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new CreateVenueCommand("Grand Theater", "123 Main St"));
        Assert.Empty(result.Errors);
    }
}

public class UpdateVenueCommandValidatorTests
{
    private readonly UpdateVenueCommandValidator _validator = new();

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var result = _validator.Validate(new UpdateVenueCommand(Guid.Empty, "Venue", "123 Main St"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateVenueCommand.VenueId));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Name_Empty_Fails(string? name)
    {
        var result = _validator.Validate(new UpdateVenueCommand(Guid.NewGuid(), name!, "123 Main St"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateVenueCommand.Name));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new UpdateVenueCommand(Guid.NewGuid(), "Venue", "123 Main St"));
        Assert.Empty(result.Errors);
    }
}

public class AddSeatsCommandValidatorTests
{
    private readonly AddSeatsCommandValidator _validator = new();

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.Empty,
            [new SeatInput("A", "1", "1", "Regular")]));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AddSeatsCommand.VenueId));
    }

    [Fact]
    public void Seats_Empty_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(), []));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AddSeatsCommand.Seats));
    }

    [Fact]
    public void Seats_Exceeds5000_Fails()
    {
        var seats = Enumerable.Range(0, 5001)
            .Select(i => new SeatInput("A", "1", i.ToString(), "Regular"))
            .ToList();
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(), seats));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("5000"));
    }

    [Fact]
    public void Seat_EmptySection_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(),
            [new SeatInput("", "1", "1", "Regular")]));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Section"));
    }

    [Fact]
    public void Seat_EmptyRow_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(),
            [new SeatInput("A", "", "1", "Regular")]));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Row"));
    }

    [Fact]
    public void Seat_EmptyNumber_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(),
            [new SeatInput("A", "1", "", "Regular")]));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Number"));
    }

    [Fact]
    public void Seat_EmptyCategory_Fails()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(),
            [new SeatInput("A", "1", "1", "")]));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Category"));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new AddSeatsCommand(Guid.NewGuid(),
            [new SeatInput("A", "1", "1", "Regular"), new SeatInput("A", "1", "2", "VIP")]));
        Assert.Empty(result.Errors);
    }
}

public class UpdateSeatCommandValidatorTests
{
    private readonly UpdateSeatCommandValidator _validator = new();

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var result = _validator.Validate(new UpdateSeatCommand(Guid.Empty, Guid.NewGuid(), "A", "1", "1", "Regular"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateSeatCommand.VenueId));
    }

    [Fact]
    public void SeatId_Empty_Fails()
    {
        var result = _validator.Validate(new UpdateSeatCommand(Guid.NewGuid(), Guid.Empty, "A", "1", "1", "Regular"));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateSeatCommand.SeatId));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new UpdateSeatCommand(Guid.NewGuid(), Guid.NewGuid(), "A", "1", "1", "Regular"));
        Assert.Empty(result.Errors);
    }
}

public class DeleteSeatCommandValidatorTests
{
    private readonly DeleteSeatCommandValidator _validator = new();

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var result = _validator.Validate(new DeleteSeatCommand(Guid.Empty, Guid.NewGuid()));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(DeleteSeatCommand.VenueId));
    }

    [Fact]
    public void SeatId_Empty_Fails()
    {
        var result = _validator.Validate(new DeleteSeatCommand(Guid.NewGuid(), Guid.Empty));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(DeleteSeatCommand.SeatId));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new DeleteSeatCommand(Guid.NewGuid(), Guid.NewGuid()));
        Assert.Empty(result.Errors);
    }
}

public class CreateEventCommandValidatorTests
{
    private readonly CreateEventCommandValidator _validator = new();

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var result = _validator.Validate(new CreateEventCommand(Guid.Empty, "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEventCommand.VenueId));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Name_Empty_Fails(string? name)
    {
        var result = _validator.Validate(new CreateEventCommand(Guid.NewGuid(), name!, "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEventCommand.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Description_Empty_Fails(string? description)
    {
        var result = _validator.Validate(new CreateEventCommand(Guid.NewGuid(), "Concert", description!,
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEventCommand.Description));
    }

    [Fact]
    public void BookingClosesAt_AfterStartsAt_Fails()
    {
        var result = _validator.Validate(new CreateEventCommand(Guid.NewGuid(), "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(25), DateTimeOffset.UtcNow.AddDays(30)));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Booking close time must be before"));
    }

    [Fact]
    public void BookingClosesAt_EqualStartsAt_Fails()
    {
        var now = DateTimeOffset.UtcNow.AddDays(30);
        var result = _validator.Validate(new CreateEventCommand(Guid.NewGuid(), "Concert", "Desc", now, now));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Booking close time must be before"));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new CreateEventCommand(Guid.NewGuid(), "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Empty(result.Errors);
    }
}

public class UpdateEventCommandValidatorTests
{
    private readonly UpdateEventCommandValidator _validator = new();

    [Fact]
    public void EventId_Empty_Fails()
    {
        var result = _validator.Validate(new UpdateEventCommand(Guid.Empty, "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateEventCommand.EventId));
    }

    [Fact]
    public void BookingClosesAt_AfterStartsAt_Fails()
    {
        var result = _validator.Validate(new UpdateEventCommand(Guid.NewGuid(), "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(25), DateTimeOffset.UtcNow.AddDays(30)));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Booking close time must be before"));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var result = _validator.Validate(new UpdateEventCommand(Guid.NewGuid(), "Concert", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25)));
        Assert.Empty(result.Errors);
    }
}
