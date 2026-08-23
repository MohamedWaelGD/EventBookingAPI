using Identity.Application.Abstractions;
using MediatR;

namespace Identity.Application.Queries.GetProfile;

public class GetProfileQueryHandler(
    IUserRepository userRepository)
    : IRequestHandler<GetProfileQuery, GetProfileResponse?>
{
    public async Task<GetProfileResponse?> Handle(
        GetProfileQuery request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId);
        if (user is null) return null;

        return new GetProfileResponse(user.Id, user.Name, user.Email, user.Role, user.CreatedAt);
    }
}
