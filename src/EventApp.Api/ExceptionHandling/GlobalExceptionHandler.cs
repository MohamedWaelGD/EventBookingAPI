using EventApp.SharedKernel;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventApp.Api.ExceptionHandling;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

            await httpContext.Response.WriteAsJsonAsync(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Type = "https://httpstatuses.com/400",
                Instance = httpContext.Request.Path
            }, cancellationToken);

            return true;
        }

        var (statusCode, detail, extensions) = exception switch
        {
            ConflictException ex =>
                (StatusCodes.Status409Conflict, ex.Message, ex.ExtensionData),
            InvalidCredentialsException =>
                (StatusCodes.Status401Unauthorized, "Invalid email or password.", null),
            NotFoundException ex =>
                (StatusCodes.Status404NotFound, ex.Message, null),
            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null)
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception {ExceptionType}", exception.GetType().Name);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(statusCode),
            Detail = detail,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        };

        if (extensions is { Count: > 0 })
        {
            foreach (var kvp in extensions)
            {
                problemDetails.Extensions[kvp.Key] = kvp.Value;
            }
        }

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }

    private static string GetTitle(int statusCode) => statusCode switch
    {
        400 => "Validation failed",
        401 => "Unauthorized",
        404 => "Not found",
        409 => "Conflict",
        _ => "Error"
    };
}
