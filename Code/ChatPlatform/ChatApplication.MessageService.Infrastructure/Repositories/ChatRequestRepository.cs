using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using ChatApplication.MessageService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Infrastructure.Repositories;

public sealed class ChatRequestRepository : IChatRequestRepository
{
    private readonly MessageDbContext _dbContext;

    public ChatRequestRepository(MessageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsPendingRequestAsync(
        Guid senderId,
        Guid receiverId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ChatRequests.AnyAsync(
            request =>
                request.Status == ChatRequestStatus.Pending &&
                (
                    (request.SenderId == senderId &&
                     request.ReceiverId == receiverId)
                    ||
                    (request.SenderId == receiverId &&
                     request.ReceiverId == senderId)
                ),
            cancellationToken);
    }

    public Task<bool> HasDirectConversationAsync(
        Guid user1Id,
        Guid user2Id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Conversations.AnyAsync(
            conversation =>
                conversation.Type == ConversationType.Direct &&
                conversation.Members.Any(member =>
                    member.UserId == user1Id &&
                    member.LeftAtUtc == null) &&
                conversation.Members.Any(member =>
                    member.UserId == user2Id &&
                    member.LeftAtUtc == null),
            cancellationToken);
    }

    public Task<ChatRequest?> GetByIdAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ChatRequests
            .Include(request => request.Sender)
            .Include(request => request.Receiver)
            .FirstOrDefaultAsync(
                request => request.Id == requestId,
                cancellationToken);
    }

    public Task<List<ChatRequest>> GetPendingRequestsAsync(
        Guid receiverId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ChatRequests
            .AsNoTracking()
            .Include(request => request.Sender)
            .Include(request => request.Receiver)
            .Where(request =>
                request.ReceiverId == receiverId &&
                request.Status == ChatRequestStatus.Pending)
            .OrderByDescending(request => request.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public void Add(ChatRequest request)
    {
        _dbContext.ChatRequests.Add(request);
    }
}