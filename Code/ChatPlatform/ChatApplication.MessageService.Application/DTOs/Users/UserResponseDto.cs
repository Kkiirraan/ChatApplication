namespace ChatApplication.MessageService.Application.DTOs.Users;

public sealed record UserResponseDto(
    Guid Id,
    string Username,
    string? ProfileImageUrl,
    bool IsActive
);