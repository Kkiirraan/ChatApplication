using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Domain.Entities;

public class Conversation
{
    public Guid Id { get; set; }

    public ConversationType Type { get; set; }

    public string? Name { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ConversationMember> Members { get; set; }
        = new List<ConversationMember>();

    public ICollection<Message> Messages { get; set; }
        = new List<Message>();
}