using EventApp.SharedKernel;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Commands.Register;

public class RegisterUserCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IIdentityUnitOfWork unitOfWork,
    ILogger<RegisterUserCommandHandler> logger)
    : IRequestHandler<RegisterUserCommand, RegisterUserResponse>
{
    public async Task<RegisterUserResponse> Handle(
        RegisterUserCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existing = await userRepository.GetByEmailAsync(normalizedEmail);
        if (existing is not null)
            throw new ConflictException("A user with this email already exists.");

        var hash = passwordHasher.Hash(request.Password);
        var user = User.Create(Guid.NewGuid(), request.Name, normalizedEmail, hash, "User");

        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Identity user {UserId} registered with role {Role}",
            user.Id,
            user.Role);

        var token = jwtTokenGenerator.Generate(user.Id, user.Email, user.Role);
        return new RegisterUserResponse(token, user.Email, user.Name, user.Role);
    }
}
