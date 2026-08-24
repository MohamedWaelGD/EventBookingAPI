using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace UnitTests;

public class NotificationsDomainTests
{
    [Fact]
    public void Create_ShouldSetAllPropertiesCorrectly()
    {
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var notification = Notification.Create(
            id, userId, bookingId,
            NotificationType.BookingConfirmation,
            "Booking Confirmed",
            "Your booking is confirmed.");

        Assert.Equal(id, notification.Id);
        Assert.Equal(userId, notification.UserId);
        Assert.Equal(bookingId, notification.BookingId);
        Assert.Equal(NotificationType.BookingConfirmation, notification.Type);
        Assert.Equal("Booking Confirmed", notification.Title);
        Assert.Equal("Your booking is confirmed.", notification.Message);
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.False(notification.IsRead);
        Assert.NotEqual(default, notification.CreatedAt);
        Assert.NotEqual(default, notification.SentAt.Value);
        Assert.Null(notification.ReadAt);
    }

    [Fact]
    public void Create_WithNullBookingId_ShouldSetBookingIdNull()
    {
        var notification = Notification.Create(
            Guid.NewGuid(), Guid.NewGuid(), null,
            NotificationType.PaymentFailure,
            "Payment Failed",
            "Payment failed message.");

        Assert.Null(notification.BookingId);
    }

    [Fact]
    public void MarkRead_ShouldSetIsReadAndReadAt()
    {
        var notification = Notification.Create(
            Guid.NewGuid(), Guid.NewGuid(), null,
            NotificationType.BookingConfirmation,
            "Title", "Message");

        notification.MarkRead();

        Assert.True(notification.IsRead);
        Assert.NotNull(notification.ReadAt);
    }

    [Fact]
    public void MarkRead_CalledTwice_ShouldBeIdempotent()
    {
        var notification = Notification.Create(
            Guid.NewGuid(), Guid.NewGuid(), null,
            NotificationType.BookingCancellation,
            "Title", "Message");

        notification.MarkRead();
        var firstReadAt = notification.ReadAt;

        notification.MarkRead();

        Assert.Equal(firstReadAt, notification.ReadAt);
    }

    [Theory]
    [InlineData(NotificationType.BookingConfirmation)]
    [InlineData(NotificationType.BookingCancellation)]
    [InlineData(NotificationType.PaymentSuccess)]
    [InlineData(NotificationType.PaymentFailure)]
    [InlineData(NotificationType.BookingExpiry)]
    public void Create_ShouldAcceptAllNotificationTypes(NotificationType type)
    {
        var notification = Notification.Create(
            Guid.NewGuid(), Guid.NewGuid(), null,
            type, "Title", "Message");

        Assert.Equal(type, notification.Type);
    }
}
