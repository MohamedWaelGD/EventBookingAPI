namespace EventApp.Contracts.Configuration;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";
    public string ConnectionString { get; set; } = string.Empty;
    public int EventDetailTtlSeconds { get; set; } = 600;
    public int EventSearchTtlSeconds { get; set; } = 120;
    public int AvailabilityTtlSeconds { get; set; } = 30;
    public int BookingHoldTtlSeconds { get; set; } = 600;
    public string BookingHoldKeyPrefix { get; set; } = "booking:hold:";
}
