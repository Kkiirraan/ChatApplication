namespace ChatApplication.MessageService.Domain.Entities;

public class Attachment
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string StorageKey { get; set; } = string.Empty;

    public DateTime UploadedAtUtc { get; set; }

    public Message Message { get; set; } = null!;
}