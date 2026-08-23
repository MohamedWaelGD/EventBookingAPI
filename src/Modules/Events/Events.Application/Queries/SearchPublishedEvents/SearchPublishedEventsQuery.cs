using MediatR;
using Events.Application.DTOs;

namespace Events.Application.Queries.SearchPublishedEvents;

public record SearchPublishedEventsQuery(
    string? Search = null,
    Guid? VenueId = null,
    DateTimeOffset? StartsFrom = null,
    DateTimeOffset? StartsTo = null,
    string SortBy = "startsAt",
    string SortOrder = "asc",
    int Page = 1,
    int PageSize = 20) : IRequest<EventSearchResult>;

public record EventSearchResult(
    IReadOnlyList<EventListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
