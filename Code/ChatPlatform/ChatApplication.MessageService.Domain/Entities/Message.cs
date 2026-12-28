using ChatApplication.MessageService.Domain.Enums;
using System.Net.Mail;

namespace ChatApplication.MessageService.Domain.Entities;

public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderId { get; set; }

    public MessageType Type { get; set; }

    public string? Content { get; set; }

    public Guid? ReplyToMessageId { get; set; }

    public Guid? ForwardedFromMessageId { get; set; }

    public DateTime SentAtUtc { get; set; }

    public DateTime? EditedAtUtc { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public Message? ReplyToMessage { get; set; }

    public Message? ForwardedFromMessage { get; set; }

    public ICollection<Message> Replies { get; set; }
        = new List<Message>();

    public ICollection<Attachment> Attachments { get; set; }
        = new List<Attachment>();

    public ICollection<MessageReaction> Reactions { get; set; }
        = new List<MessageReaction>();

    public ICollection<MessageReceipt> Receipts { get; set; }
        = new List<MessageReceipt>();
}
