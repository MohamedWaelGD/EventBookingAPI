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
        var (statusCode, detail) = exception switch
        {
            ValidationException ex =>
                (StatusCodes.Status400BadRequest, FormatValidationErrors(ex)),
            ConflictException ex =>
                (StatusCodes.Status409Conflict, ex.Message),
            InvalidCredentialsException =>
                (StatusCodes.Status401Unauthorized, "Invalid email or password."),
            NotFoundException ex =>
                (StatusCodes.Status404NotFound, ex.Message),
            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception {ExceptionType}", exception.GetType().Name);
        }

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(statusCode),
            Detail = detail,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        }, cancellationToken);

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

    private static string FormatValidationErrors(ValidationException ex)
    {
        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray());

        return System.Text.Json.JsonSerializer.Serialize(errors);
    }
}
