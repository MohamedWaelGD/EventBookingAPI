using MediatR;

namespace Identity.Application.Queries.GetProfile;

public record GetProfileQuery(Guid UserId) : IRequest<GetProfileResponse?>;

public record GetProfileResponse(Guid Id, string Name, string Email, string Role, DateTimeOffset CreatedAt);
