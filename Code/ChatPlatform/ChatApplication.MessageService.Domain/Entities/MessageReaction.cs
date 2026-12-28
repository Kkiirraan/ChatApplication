namespace ChatApplication.MessageService.Domain.Entities;

public class MessageReaction
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public Guid UserId { get; set; }

    public string ReactionType { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public Message Message { get; set; } = null!;
}