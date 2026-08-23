using MediatR;

namespace Identity.Application.Commands.Register;

public record RegisterUserCommand(
    string Name,
    string Email,
    string Password) : IRequest<RegisterUserResponse>;

public record RegisterUserResponse(string Token, string Email, string Name, string Role);
