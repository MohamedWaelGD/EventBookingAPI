namespace EventApp.SharedKernel;

public class ConflictException : Exception
{
    public IDictionary<string, object?> ExtensionData { get; }

    public ConflictException(string message)
        : base(message)
    {
        ExtensionData = new Dictionary<string, object?>();
    }

    public ConflictException(string message, IDictionary<string, object?> extensionData)
        : base(message)
    {
        ExtensionData = extensionData;
    }
}
