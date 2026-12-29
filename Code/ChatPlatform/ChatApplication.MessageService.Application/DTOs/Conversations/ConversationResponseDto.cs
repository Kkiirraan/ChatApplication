using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Application.DTOs.Conversations;

public sealed record ConversationResponseDto(
    Guid Id,
    ConversationType Type,
    string? Name,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc,
    List<Guid> MemberIds
);