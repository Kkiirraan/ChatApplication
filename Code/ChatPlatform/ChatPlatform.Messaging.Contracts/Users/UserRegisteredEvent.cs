namespace ChatPlatform.Messaging.Contracts.Users;

public sealed class UserRegisteredEvent
{
    public Guid EventId { get; init; }
    public Guid UserId { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PhoneCountryCode { get; set; } = default!; // e.g. "+91"
    public string PhoneNumber { get; set; } = default!;
    public DateOnly Birthday { get; set; }

}
