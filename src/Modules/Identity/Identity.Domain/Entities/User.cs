using EventApp.SharedKernel;

namespace Identity.Domain.Entities;

public class User : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public void UpdateName(string name)
    {
        Name = name;
    }

    public static User Create(Guid id, string name, string email, string passwordHash, string role)
    {
        var user = new User
        {
            Id = id,
            Name = name,
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = DateTimeOffset.UtcNow
        };
        return user;
    }
}
