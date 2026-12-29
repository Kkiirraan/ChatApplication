namespace ChatApplication.MessageService.Application.DTOs.Messages;

public sealed record AddReactionDto(
    Guid MessageId,
    string ReactionType
);
