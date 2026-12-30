using ChatApplication.MessageService.Application.DTOs.Users;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;

    public UserService(
    IUserRepository userRepository,
    ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
    }

    public async Task<IReadOnlyList<UserResponseDto>> SearchUsersAsync(
       string searchTerm,
       CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            throw new ArgumentException(
                "Search term cannot be empty.");
        }

        searchTerm = searchTerm.Trim();

        var users = await _userRepository.SearchUsersAsync(
             searchTerm,
             _currentUserService.UserId,
             50,
             cancellationToken);

        return users.Select(user => new UserResponseDto(
          user.Id,
          user.Username,
          user.ProfileImageUrl,
          user.IsActive
      )).ToList();

    }
}
