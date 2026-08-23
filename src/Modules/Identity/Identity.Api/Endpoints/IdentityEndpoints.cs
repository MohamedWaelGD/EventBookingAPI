using System.Security.Claims;
using Identity.Application.Commands.Login;
using Identity.Application.Commands.Register;
using Identity.Application.Commands.UpdateProfile;
using Identity.Application.Queries.GetProfile;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Endpoints;

public static class IdentityEndpoints
{
    public static WebApplication MapIdentityEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/identity")
            .WithTags("Identity");

        group.MapPost("/register", async (
            [FromBody] RegisterUserCommand command,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(command);
            return Results.Created("/api/identity/profile", result);
        })
        .WithName("Register")
        .AllowAnonymous()
        .WithSummary("Register a new user")
        .WithDescription("Creates a new user account. The email is normalized to lowercase and must be unique. The password is hashed with BCrypt before persisting. Returns a signed JWT so the caller is immediately authenticated.")
        .Produces<RegisterUserResponse>(StatusCodes.Status201Created)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapPost("/login", async (
            [FromBody] LoginCommand command,
            [FromServices] ISender sender) =>
        {
            var result = await sender.Send(command);
            return Results.Ok(result);
        })
        .WithName("Login")
        .AllowAnonymous()
        .WithSummary("Log in")
        .WithDescription("Authenticates a user by email and password. Returns a signed JWT token on success.")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        group.MapGet("/profile", async (
            HttpContext http,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var profile = await sender.Send(new GetProfileQuery(userId.Value));
            return profile is not null ? Results.Ok(profile) : Results.NotFound();
        })
        .WithName("GetProfile")
        .RequireAuthorization()
        .WithSummary("Get current user profile")
        .WithDescription("Returns the profile of the currently authenticated user. Requires a valid JWT in the Authorization header.")
        .Produces<GetProfileResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        group.MapPut("/profile", async (
            HttpContext http,
            [FromBody] UpdateProfileRequest request,
            [FromServices] ISender sender) =>
        {
            var userId = GetUserId(http);
            if (userId is null) return Results.Unauthorized();

            var command = new UpdateProfileCommand(userId.Value, request.Name);
            var profile = await sender.Send(command);
            return profile is not null ? Results.Ok(profile) : Results.NotFound();
        })
        .WithName("UpdateProfile")
        .RequireAuthorization()
        .WithSummary("Update current user profile")
        .WithDescription("Updates the name of the currently authenticated user. Requires a valid JWT in the Authorization header.")
        .Produces<UpdateProfileResponse>(StatusCodes.Status200OK)
        .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        return app;
    }

    private static Guid? GetUserId(HttpContext http)
    {
        var sub = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? http.User.FindFirstValue("sub");
        return sub is not null ? Guid.Parse(sub) : null;
    }
}

public record UpdateProfileRequest(string Name);
