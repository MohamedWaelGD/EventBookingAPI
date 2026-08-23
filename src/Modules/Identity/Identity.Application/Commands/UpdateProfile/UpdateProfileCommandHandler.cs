using Identity.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Commands.UpdateProfile;

public class UpdateProfileCommandHandler(
    IUserRepository userRepository,
    IIdentityUnitOfWork unitOfWork,
    ILogger<UpdateProfileCommandHandler> logger)
    : IRequestHandler<UpdateProfileCommand, UpdateProfileResponse?>
{
    public async Task<UpdateProfileResponse?> Handle(
        UpdateProfileCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId);
        if (user is null) return null;

        user.UpdateName(request.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Identity user {UserId} profile updated",
            user.Id);

        return new UpdateProfileResponse(user.Id, user.Name, user.Email, user.Role, user.CreatedAt);
    }
}
