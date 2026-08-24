using FluentValidation.TestHelper;
using Notifications.Application.Commands.MarkNotificationAsRead;
using Notifications.Application.Commands.ProcessPaymentCompleted;
using Notifications.Application.Commands.ProcessPaymentFailed;
using Notifications.Application.Queries.GetMyNotifications;
using EventApp.Contracts.Modules.Payments;
using EventApp.Contracts.Modules.Bookings;

namespace UnitTests;

public class NotificationsValidatorTests
{
    [Fact]
    public async Task GetMyNotificationsQuery_ShouldFail_WhenUserIdIsEmpty()
    {
        var validator = new GetMyNotificationsQueryValidator();
        var query = new GetMyNotificationsQuery(Guid.Empty);

        var result = await validator.TestValidateAsync(query);

        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }

    [Fact]
    public async Task GetMyNotificationsQuery_ShouldFail_WhenPageIsZero()
    {
        var validator = new GetMyNotificationsQueryValidator();
        var query = new GetMyNotificationsQuery(Guid.NewGuid(), Page: 0);

        var result = await validator.TestValidateAsync(query);

        result.ShouldHaveValidationErrorFor(x => x.Page);
    }

    [Fact]
    public async Task GetMyNotificationsQuery_ShouldFail_WhenPageSizeExceeds100()
    {
        var validator = new GetMyNotificationsQueryValidator();
        var query = new GetMyNotificationsQuery(Guid.NewGuid(), PageSize: 101);

        var result = await validator.TestValidateAsync(query);

        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    [Fact]
    public async Task GetMyNotificationsQuery_ShouldPass_WithValidInput()
    {
        var validator = new GetMyNotificationsQueryValidator();
        var query = new GetMyNotificationsQuery(Guid.NewGuid(), Page: 1, PageSize: 20);

        var result = await validator.TestValidateAsync(query);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task MarkNotificationAsRead_ShouldFail_WhenUserIdIsEmpty()
    {
        var validator = new MarkNotificationAsReadCommandValidator();
        var command = new MarkNotificationAsReadCommand(Guid.Empty, Guid.NewGuid());

        var result = await validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }

    [Fact]
    public async Task MarkNotificationAsRead_ShouldFail_WhenNotificationIdIsEmpty()
    {
        var validator = new MarkNotificationAsReadCommandValidator();
        var command = new MarkNotificationAsReadCommand(Guid.NewGuid(), Guid.Empty);

        var result = await validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.NotificationId);
    }

    [Fact]
    public async Task MarkNotificationAsRead_ShouldPass_WithValidInput()
    {
        var validator = new MarkNotificationAsReadCommandValidator();
        var command = new MarkNotificationAsReadCommand(Guid.NewGuid(), Guid.NewGuid());

        var result = await validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task ProcessPaymentCompleted_ShouldFail_WhenBookingIdIsEmpty()
    {
        var validator = new ProcessPaymentCompletedCommandValidator();
        var command = new ProcessPaymentCompletedCommand(new PaymentCompletedIntegrationEvent
        {
            BookingId = Guid.Empty,
            UserId = Guid.NewGuid(),
            PaymentId = Guid.NewGuid()
        });

        var result = await validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.PaymentEvent.BookingId);
    }

    [Fact]
    public async Task ProcessPaymentFailed_ShouldFail_WhenUserIdIsEmpty()
    {
        var validator = new ProcessPaymentFailedCommandValidator();
        var command = new ProcessPaymentFailedCommand(new PaymentFailedIntegrationEvent
        {
            BookingId = Guid.NewGuid(),
            UserId = Guid.Empty,
            PaymentId = Guid.NewGuid()
        });

        var result = await validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.PaymentFailedEvent.UserId);
    }
}
