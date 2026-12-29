using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Domain.Entities;

public class ChatRequest
{
    public Guid Id { get; set; }

    public Guid SenderId { get; set; }

    public Guid ReceiverId { get; set; }

    public ChatRequestStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? RespondedAtUtc { get; set; }

    // Navigation properties
    public ChatUser Sender { get; set; } = null!;

    public ChatUser Receiver { get; set; } = null!;
}