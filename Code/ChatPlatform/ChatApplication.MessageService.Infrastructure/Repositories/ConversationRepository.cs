using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Infrastructure.Repositories;

public sealed class ConversationRepository : IConversationRepository
{
    private readonly MessageDbContext _dbContext;

    public ConversationRepository(MessageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Conversations
            .Include(conversation => conversation.Members)
            .FirstOrDefaultAsync(
                conversation => conversation.Id == conversationId,
                cancellationToken);
    }

    public Task<List<Conversation>> GetUserConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Conversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.Members.Any(member =>
                    member.UserId == userId &&
                    member.LeftAtUtc == null))
            .Include(conversation => conversation.Members)
            .OrderByDescending(conversation => conversation.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ConversationMembers.AnyAsync(
            member =>
                member.ConversationId == conversationId &&
                member.UserId == userId &&
                member.LeftAtUtc == null,
            cancellationToken);
    }

    public Task<ConversationMember?> GetMembershipAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ConversationMembers
            .FirstOrDefaultAsync(
                member =>
                    member.ConversationId == conversationId &&
                    member.UserId == userId,
                cancellationToken);
    }

    public Task<int> GetActiveAdminCountAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ConversationMembers.CountAsync(
            member =>
                member.ConversationId == conversationId &&
                member.Role == Domain.Enums.MemberRole.Admin &&
                member.LeftAtUtc == null,
            cancellationToken);
    }

    public void AddConversation(Conversation conversation)
    {
        _dbContext.Conversations.Add(conversation);
    }

    public void AddMember(ConversationMember member)
    {
        _dbContext.ConversationMembers.Add(member);
    }
}