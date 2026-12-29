using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Application.DTOs.ChatRequests;

public sealed record ChatRequestResponseDto(
    Guid Id,
    Guid SenderId,
    string SenderUsername,
    Guid ReceiverId,
    string ReceiverUsername,
    ChatRequestStatus Status,
    DateTime CreatedAtUtc,
    DateTime? RespondedAtUtc
);
