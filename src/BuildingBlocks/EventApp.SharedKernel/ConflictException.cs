namespace EventApp.SharedKernel;

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
