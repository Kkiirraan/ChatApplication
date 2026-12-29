namespace ChatApplication.MessageService.Application.DTOs.Conversations;

public sealed record CreateGroupConversationDto(
    string Name,
    List<Guid> MemberIds
);