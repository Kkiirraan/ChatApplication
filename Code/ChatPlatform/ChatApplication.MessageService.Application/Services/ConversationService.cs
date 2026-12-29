using ChatApplication.MessageService.Application.DTOs.Conversations;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class ConversationService : IConversationService
{
    private readonly IMessageDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public ConversationService(
        IMessageDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<ConversationResponseDto> CreateGroupAsync(
        CreateGroupConversationDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new BusinessException(
                "Group name cannot be empty.");
        }

        if (request.Name.Trim().Length > 200)
        {
            throw new BusinessException(
                "Group name cannot exceed 200 characters.");
        }

        // Remove duplicate IDs and prevent adding the creator twice.
        var memberIds = request.MemberIds
            .Where(id => id != currentUserId)
            .Distinct()
            .ToList();

        if (memberIds.Count == 0)
        {
            throw new BusinessException(
                "A group must have at least one other member.");
        }

        if (memberIds.Count > 500)
        {
            throw new BusinessException(
                "A group cannot contain more than 500 members.");
        }

        var activeUsers = await _dbContext.ChatUsers
            .Where(x =>
                memberIds.Contains(x.Id) &&
                x.IsActive)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (activeUsers.Count != memberIds.Count)
        {
            throw new BusinessException(
                "One or more selected users do not exist or are inactive.");
        }

        var now = DateTime.UtcNow;

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Type = ConversationType.Group,
            Name = request.Name.Trim(),
            CreatedByUserId = currentUserId,
            CreatedAtUtc = now
        };

        conversation.Members.Add(new ConversationMember
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            UserId = currentUserId,
            Role = MemberRole.Admin,
            JoinedAtUtc = now
        });

        foreach (var memberId in memberIds)
        {
            conversation.Members.Add(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = memberId,
                Role = MemberRole.Member,
                JoinedAtUtc = now
            });
        }

        _dbContext.Conversations.Add(conversation);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapConversation(conversation);
    }

    public async Task<IReadOnlyList<ConversationResponseDto>>
        GetMyConversationsAsync(
            CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var conversations = await _dbContext.Conversations
            .AsNoTracking()
            .Where(x => x.Members.Any(m =>
                m.UserId == currentUserId &&
                m.LeftAtUtc == null))
            .OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc)
            .Select(x => new ConversationResponseDto(
                x.Id,
                x.Type,
                x.Name,
                x.CreatedByUserId,
                x.CreatedAtUtc,
                x.Members
                    .Where(m => m.LeftAtUtc == null)
                    .Select(m => m.UserId)
                    .ToList()))
            .ToListAsync(cancellationToken);

        return conversations;
    }

    public async Task<ConversationResponseDto> GetConversationAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _dbContext.Conversations
            .AsNoTracking()
            .Where(x =>
                x.Id == conversationId &&
                x.Members.Any(m =>
                    m.UserId == currentUserId &&
                    m.LeftAtUtc == null))
            .Select(x => new ConversationResponseDto(
                x.Id,
                x.Type,
                x.Name,
                x.CreatedByUserId,
                x.CreatedAtUtc,
                x.Members
                    .Where(m => m.LeftAtUtc == null)
                    .Select(m => m.UserId)
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return conversation ?? throw new NotFoundException(
            "Conversation was not found or you are not a member.");
    }

    public async Task AddMemberAsync(
        Guid conversationId,
        AddConversationMemberDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _dbContext.Conversations
            .Include(x => x.Members)
            .FirstOrDefaultAsync(
                x => x.Id == conversationId,
                cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException(
                "Conversation was not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new BusinessException(
                "Members can only be added to group conversations.");
        }

        await EnsureAdminAsync(
            conversation,
            currentUserId);

        var userExists = await _dbContext.ChatUsers
            .AnyAsync(
                x => x.Id == request.UserId && x.IsActive,
                cancellationToken);

        if (!userExists)
        {
            throw new NotFoundException(
                "User was not found or is inactive.");
        }

        var existingMember = conversation.Members
            .FirstOrDefault(x => x.UserId == request.UserId);

        if (existingMember is not null)
        {
            if (existingMember.LeftAtUtc is null)
            {
                throw new BusinessException(
                    "User is already a group member.");
            }

            // Reactivate an existing membership record.
            existingMember.LeftAtUtc = null;
            existingMember.JoinedAtUtc = DateTime.UtcNow;
            existingMember.Role = MemberRole.Member;
        }
        else
        {
            conversation.Members.Add(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = request.UserId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            });
        }

        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _dbContext.Conversations
            .Include(x => x.Members)
            .FirstOrDefaultAsync(
                x => x.Id == conversationId,
                cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException(
                "Conversation was not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new BusinessException(
                "Members cannot be removed from direct conversations.");
        }

        await EnsureAdminAsync(conversation, currentUserId);

        var member = conversation.Members
            .FirstOrDefault(x =>
                x.UserId == userId &&
                x.LeftAtUtc == null);

        if (member is null)
        {
            throw new NotFoundException(
                "Active member was not found.");
        }

        if (userId == conversation.CreatedByUserId)
        {
            throw new BusinessException(
                "The group creator cannot be removed.");
        }

        member.LeftAtUtc = DateTime.UtcNow;
        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LeaveConversationAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _dbContext.Conversations
            .Include(x => x.Members)
            .FirstOrDefaultAsync(
                x => x.Id == conversationId,
                cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException(
                "Conversation was not found.");
        }

        if (conversation.Type == ConversationType.Direct)
        {
            throw new BusinessException(
                "You cannot leave a direct conversation.");
        }

        var member = conversation.Members
            .FirstOrDefault(x =>
                x.UserId == currentUserId &&
                x.LeftAtUtc == null);

        if (member is null)
        {
            throw new ForbiddenException(
                "You are not an active member of this group.");
        }

        var activeAdmins = conversation.Members
            .Count(x =>
                x.Role == MemberRole.Admin &&
                x.LeftAtUtc == null);

        if (member.Role == MemberRole.Admin && activeAdmins == 1)
        {
            throw new BusinessException(
                "Assign another administrator before leaving the group.");
        }

        member.LeftAtUtc = DateTime.UtcNow;
        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureAdminAsync(
        Conversation conversation,
        Guid userId)
    {
        var isAdmin = conversation.Members.Any(x =>
            x.UserId == userId &&
            x.Role == MemberRole.Admin &&
            x.LeftAtUtc == null);

        if (!isAdmin)
        {
            throw new ForbiddenException(
                "Only active group administrators can perform this operation.");
        }

        await Task.CompletedTask;
    }

    private static ConversationResponseDto MapConversation(
        Conversation conversation)
    {
        return new ConversationResponseDto(
            conversation.Id,
            conversation.Type,
            conversation.Name,
            conversation.CreatedByUserId,
            conversation.CreatedAtUtc,
            conversation.Members
                .Where(x => x.LeftAtUtc == null)
                .Select(x => x.UserId)
                .ToList());
    }
}
