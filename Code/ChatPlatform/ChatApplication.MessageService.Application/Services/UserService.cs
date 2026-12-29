using ChatApplication.MessageService.Application.DTOs.Users;
using ChatApplication.MessageService.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IMessageDbContext _dbContext;

    public UserService(IMessageDbContext dbContext)
    {
        _dbContext = dbContext;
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

        var users = await _dbContext.ChatUsers
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                user.Username.Contains(searchTerm))
            .OrderBy(user => user.Username)
            .Take(50)
            .Select(user => new UserResponseDto(
                user.Id,
                user.Username,
                user.ProfileImageUrl,
                user.IsActive))
            .ToListAsync(cancellationToken);

        return users;
    }
}
