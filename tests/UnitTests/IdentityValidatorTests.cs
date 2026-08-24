using FluentValidation;
using Identity.Application.Commands.Login;
using Identity.Application.Commands.Register;
using Identity.Application.Commands.UpdateProfile;
using Identity.Application.Queries.GetProfile;

namespace UnitTests;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Name_Empty_Fails(string? name)
    {
        var command = new RegisterUserCommand(name!, "test@example.com", "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Name));
    }

    [Fact]
    public void Name_ExceedsMaxLength_Fails()
    {
        var command = new RegisterUserCommand(new string('A', 201), "test@example.com", "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Email_Empty_Fails(string? email)
    {
        var command = new RegisterUserCommand("Test User", email!, "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@")]
    [InlineData("@missing.com")]
    public void Email_Invalid_Fails(string email)
    {
        var command = new RegisterUserCommand("Test User", email, "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Email_ExceedsMaxLength_Fails()
    {
        var command = new RegisterUserCommand("Test User", new string('a', 309) + "@example.com", "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Password_Empty_Fails(string? password)
    {
        var command = new RegisterUserCommand("Test User", "test@example.com", password!);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Password));
    }

    [Fact]
    public void Password_TooShort_Fails()
    {
        var command = new RegisterUserCommand("Test User", "test@example.com", "Short1!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Password));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new RegisterUserCommand("Test User", "test@example.com", "Password123!");
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}

public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Email_Empty_Fails(string? email)
    {
        var command = new LoginCommand(email!, "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginCommand.Email));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@")]
    public void Email_Invalid_Fails(string email)
    {
        var command = new LoginCommand(email, "Password123!");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Password_Empty_Fails(string? password)
    {
        var command = new LoginCommand("test@example.com", password!);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginCommand.Password));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new LoginCommand("test@example.com", "Password123!");
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}

public class UpdateProfileCommandValidatorTests
{
    private readonly UpdateProfileCommandValidator _validator = new();

    [Fact]
    public void UserId_Empty_Fails()
    {
        var command = new UpdateProfileCommand(Guid.Empty, "New Name");
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProfileCommand.UserId));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Name_Empty_Fails(string? name)
    {
        var command = new UpdateProfileCommand(Guid.NewGuid(), name!);
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProfileCommand.Name));
    }

    [Fact]
    public void Name_ExceedsMaxLength_Fails()
    {
        var command = new UpdateProfileCommand(Guid.NewGuid(), new string('A', 201));
        var result = _validator.Validate(command);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProfileCommand.Name));
    }

    [Fact]
    public void ValidCommand_Passes()
    {
        var command = new UpdateProfileCommand(Guid.NewGuid(), "New Name");
        var result = _validator.Validate(command);
        Assert.Empty(result.Errors);
    }
}

public class GetProfileQueryValidatorTests
{
    private readonly GetProfileQueryValidator _validator = new();

    [Fact]
    public void UserId_Empty_Fails()
    {
        var query = new GetProfileQuery(Guid.Empty);
        var result = _validator.Validate(query);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetProfileQuery.UserId));
    }

    [Fact]
    public void ValidQuery_Passes()
    {
        var query = new GetProfileQuery(Guid.NewGuid());
        var result = _validator.Validate(query);
        Assert.Empty(result.Errors);
    }
}
