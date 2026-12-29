namespace ChatApplication.MessageService.Application.DTOs.Messages;

public sealed record MarkMessageReadDto(
    Guid MessageId
);
