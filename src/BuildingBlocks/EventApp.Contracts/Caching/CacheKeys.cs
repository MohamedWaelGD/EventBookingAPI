namespace EventApp.Contracts.Caching;

public static class CacheKeys
{
    public static string EventDetail(Guid eventId) => $"event:detail:{eventId}";
    public static string EventSearch(string? search, Guid? venueId, DateTimeOffset? startsFrom, DateTimeOffset? startsTo, string sortBy, string sortOrder, int page, int pageSize)
    {
        var searchPart = search ?? "";
        var venuePart = venueId?.ToString() ?? "";
        var fromPart = startsFrom?.Ticks.ToString() ?? "";
        var toPart = startsTo?.Ticks.ToString() ?? "";
        return $"event:search:{searchPart}:{venuePart}:{fromPart}:{toPart}:{sortBy}:{sortOrder}:{page}:{pageSize}";
    }
    public static string Availability(Guid eventId) => $"booking:availability:{eventId}";
    public static string EventSearchPrefix() => "event:search:";
}
