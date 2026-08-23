namespace EventApp.SharedKernel;

public class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException(string message = "Invalid email or password.") : base(message) { }
}
