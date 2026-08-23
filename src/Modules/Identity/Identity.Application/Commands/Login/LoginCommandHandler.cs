using Identity.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Commands.Login;

public class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    ILogger<LoginCommandHandler> logger)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await userRepository.GetByEmailAsync(normalizedEmail);
        if (user is null)
            throw new InvalidOperationException("Invalid email or password.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new InvalidOperationException("Invalid email or password.");

        logger.LogInformation(
            "Identity user {UserId} logged in as {Role}",
            user.Id,
            user.Role);

        var token = jwtTokenGenerator.Generate(user.Id, user.Email, user.Role);
        return new LoginResponse(token, user.Email, user.Name, user.Role);
    }
}
