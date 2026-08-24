namespace EventApp.Contracts.Messaging;

public static class QueueNames
{
    public const string BookingCreated = "booking.created";
    public const string BookingExpired = "booking.expired";
    public const string PaymentProcess = "payment.process";
    public const string PaymentCompleted = "payment.completed";
    public const string PaymentFailed = "payment.failed";
    public const string NotificationSend = "notification.send";
}
