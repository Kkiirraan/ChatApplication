using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Domain.Entities;

public class ConversationMember
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid UserId { get; set; }

    public MemberRole Role { get; set; } = MemberRole.Member;

    public DateTime JoinedAtUtc { get; set; }

    public DateTime? LeftAtUtc { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public ChatUser User { get; set; } = null!;
}