using MediatR;

namespace Identity.Application.Commands.UpdateProfile;

public record UpdateProfileCommand(
    Guid UserId,
    string Name) : IRequest<UpdateProfileResponse?>;

public record UpdateProfileResponse(Guid Id, string Name, string Email, string Role, DateTimeOffset CreatedAt);
