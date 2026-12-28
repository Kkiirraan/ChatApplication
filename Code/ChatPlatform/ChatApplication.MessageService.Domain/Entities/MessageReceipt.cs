using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Domain.Entities;

public class MessageReceipt
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public Guid UserId { get; set; }

    public ReceiptStatus Status { get; set; }

    public DateTime? DeliveredAtUtc { get; set; }

    public DateTime? ReadAtUtc { get; set; }

    public Message Message { get; set; } = null!;
}