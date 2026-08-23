namespace EventApp.SharedKernel;

public interface IDateTimeClock
{
    DateTime UtcNow { get; }
}

public class UtcDateTimeClock : IDateTimeClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
