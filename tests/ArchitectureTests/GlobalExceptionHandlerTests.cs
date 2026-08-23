using System.Text.Json;
using EventApp.Api.ExceptionHandling;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchitectureTests;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task ValidationErrors_AreReturnedAsStructuredFields()
    {
        var responseBody = new MemoryStream();
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/api/identity/profile";
        httpContext.Response.Body = responseBody;

        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "'Name' must not be empty."),
            new ValidationFailure("Email", "'Email' is not a valid email address.")
        ]);

        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            httpContext,
            exception,
            CancellationToken.None);

        responseBody.Position = 0;
        using var document = await JsonDocument.ParseAsync(responseBody);
        var root = document.RootElement;

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.Equal(
            "'Name' must not be empty.",
            root.GetProperty("errors").GetProperty("Name")[0].GetString());
        Assert.Equal(
            "'Email' is not a valid email address.",
            root.GetProperty("errors").GetProperty("Email")[0].GetString());
        Assert.False(root.TryGetProperty("detail", out _));
    }
}
