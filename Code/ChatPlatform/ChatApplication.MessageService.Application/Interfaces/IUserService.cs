using ChatApplication.MessageService.Application.DTOs.Users;

namespace ChatApplication.MessageService.Application.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserResponseDto>> SearchUsersAsync(string searchTerm, CancellationToken cancellationToken = default);
}
