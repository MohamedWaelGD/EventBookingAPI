namespace EventApp.Contracts.Messaging;

public static class QueueNames
{
    public const string BookingCreated = "booking.created";
    public const string BookingExpired = "booking.expired";
    public const string PaymentProcess = "payment.process";
    public const string PaymentCompleted = "payment.completed";
    public const string PaymentResult = "payment.result";
    public const string PaymentFailed = "payment.failed";
    public const string NotificationSend = "notification.send";

    public static string RetryQueue(string queue, int attempt) => $"{queue}.retry.{attempt}";
    public static string Dlq(string queue) => $"{queue}.dlq";
}
