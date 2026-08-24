using Bookings.Application.Commands.CancelBooking;
using Bookings.Application.Commands.CreateBooking;
using Bookings.Application.Commands.ProvisionInventory;
using FluentValidation;

namespace UnitTests;

public class CreateBookingCommandValidatorTests
{
    private readonly CreateBookingCommandValidator _validator = new();

    [Fact]
    public void UserId_Empty_Fails()
    {
        var command = new CreateBookingCommand(Guid.Empty, Guid.NewGuid(), [Guid.NewGuid()]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateBookingCommand.UserId));
    }

    [Fact]
    public void EventId_Empty_Fails()
    {
        var command = new CreateBookingCommand(Guid.NewGuid(), Guid.Empty, [Guid.NewGuid()]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateBookingCommand.EventId));
    }

    [Fact]
    public void EventSeatIds_Empty_Fails()
    {
        var command = new CreateBookingCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateBookingCommand.EventSeatIds));
    }

    [Fact]
    public void EventSeatIds_ContainsEmptyGuid_Fails()
    {
        var command = new CreateBookingCommand(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid(), Guid.Empty]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Event seat ID"));
    }

    [Fact]
    public void EventSeatIds_ContainsDuplicates_Fails()
    {
        var seatId = Guid.NewGuid();
        var command = new CreateBookingCommand(Guid.NewGuid(), Guid.NewGuid(), [seatId, seatId]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Duplicate"));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new CreateBookingCommand(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid(), Guid.NewGuid()]);
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}

public class CancelBookingCommandValidatorTests
{
    private readonly CancelBookingCommandValidator _validator = new();

    [Fact]
    public void UserId_Empty_Fails()
    {
        var command = new CancelBookingCommand(Guid.Empty, Guid.NewGuid());
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CancelBookingCommand.UserId));
    }

    [Fact]
    public void BookingId_Empty_Fails()
    {
        var command = new CancelBookingCommand(Guid.NewGuid(), Guid.Empty);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CancelBookingCommand.BookingId));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new CancelBookingCommand(Guid.NewGuid(), Guid.NewGuid());
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}

public class ProvisionInventoryCommandValidatorTests
{
    private readonly ProvisionInventoryCommandValidator _validator = new();

    [Fact]
    public void EventId_Empty_Fails()
    {
        var command = new ProvisionInventoryCommand(Guid.Empty, Guid.NewGuid(),
            [new SeatPriceInput(Guid.NewGuid(), 50m)]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProvisionInventoryCommand.EventId));
    }

    [Fact]
    public void VenueId_Empty_Fails()
    {
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.Empty,
            [new SeatPriceInput(Guid.NewGuid(), 50m)]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProvisionInventoryCommand.VenueId));
    }

    [Fact]
    public void Seats_Empty_Fails()
    {
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProvisionInventoryCommand.Seats));
    }

    [Fact]
    public void SeatId_Empty_Fails()
    {
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.NewGuid(),
            [new SeatPriceInput(Guid.Empty, 50m)]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Seat Id"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Price_NotPositive_Fails(decimal price)
    {
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.NewGuid(),
            [new SeatPriceInput(Guid.NewGuid(), price)]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("greater than zero"));
    }

    [Fact]
    public void DuplicateSeatIds_Fails()
    {
        var seatId = Guid.NewGuid();
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.NewGuid(),
            [new SeatPriceInput(seatId, 50m), new SeatPriceInput(seatId, 75m)]);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Duplicate"));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new ProvisionInventoryCommand(Guid.NewGuid(), Guid.NewGuid(),
            [new SeatPriceInput(Guid.NewGuid(), 50m), new SeatPriceInput(Guid.NewGuid(), 75m)]);
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}
