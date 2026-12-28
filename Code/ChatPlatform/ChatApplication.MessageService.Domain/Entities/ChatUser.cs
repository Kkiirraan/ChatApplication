namespace ChatApplication.MessageService.Domain.Entities;

public class ChatUser
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string? ProfileImageUrl { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ConversationMember> ConversationMemberships { get; set; }
        = new List<ConversationMember>();
}