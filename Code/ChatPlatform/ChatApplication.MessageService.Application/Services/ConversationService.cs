using ChatApplication.MessageService.Application.DTOs.Conversations;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class ConversationService : IConversationService
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public ConversationService(
        IConversationRepository conversationRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _conversationRepository = conversationRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<ConversationResponseDto> CreateGroupAsync(
        CreateGroupConversationDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException("Group name is required.");
        }

        if (name.Length > 200)
        {
            throw new BusinessException(
                "Group name cannot exceed 200 characters.");
        }

        var memberIds = request.MemberIds
            .Append(currentUserId)
            .Distinct()
            .ToList();

        if (memberIds.Count < 2)
        {
            throw new BusinessException(
                "A group must contain at least two users.");
        }

        if (memberIds.Count > 500)
        {
            throw new BusinessException(
                "A group cannot contain more than 500 users.");
        }

        var users = await _userRepository.GetByIdsAsync(
            memberIds, cancellationToken);

        if (users.Count != memberIds.Count ||
            users.Any(x => !x.IsActive))
        {
            throw new BusinessException(
                "One or more group members do not exist or are inactive.");
        }

        var now = DateTime.UtcNow;

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Type = ConversationType.Group,
            Name = name,
            CreatedByUserId = currentUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _conversationRepository.AddConversation(conversation);

        foreach (var userId in memberIds)
        {
            _conversationRepository.AddMember(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = userId,
                Role = userId == currentUserId
                    ? MemberRole.Admin
                    : MemberRole.Member,
                JoinedAtUtc = now
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ConversationResponseDto(
            conversation.Id,
            conversation.Type,
            conversation.Name,
            conversation.CreatedByUserId,
            conversation.CreatedAtUtc,
            memberIds);
    }

    public async Task<List<ConversationResponseDto>> GetMyConversationsAsync(
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var conversations =
            await _conversationRepository.GetUserConversationsAsync(
                currentUserId,
                cancellationToken);

        return conversations.Select(conversation =>
            new ConversationResponseDto(
                conversation.Id,
                conversation.Type,
                conversation.Name,
                conversation.CreatedByUserId,
                conversation.CreatedAtUtc,
                conversation.Members
                    .Where(member => member.LeftAtUtc == null)
                    .Select(member => member.UserId)
                    .ToList()))
            .ToList();
    }

    public async Task<ConversationResponseDto> GetConversationAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var isMember = await _conversationRepository.IsMemberAsync(
            conversationId,
            currentUserId,
            cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenException(
                "You are not a member of this conversation.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId, cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException("Conversation was not found.");
        }

        return new ConversationResponseDto(
            conversation.Id,
            conversation.Type,
            conversation.Name,
            conversation.CreatedByUserId,
            conversation.CreatedAtUtc,
            conversation.Members
                .Where(member => member.LeftAtUtc == null)
                .Select(member => member.UserId)
                .ToList());
    }

    public async Task AddMemberAsync(
        Guid conversationId,
        AddConversationMemberDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId, cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException("Conversation was not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new BusinessException(
                "Members can only be added to group conversations.");
        }

        await EnsureAdminAsync(conversationId, currentUserId, cancellationToken);

        var user = await _userRepository.GetByIdAsync(
            request.UserId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new NotFoundException(
                "The user was not found or is inactive.");
        }

        var membership = await _conversationRepository.GetMembershipAsync(
            conversationId,
            request.UserId,
            cancellationToken);

        if (membership is not null)
        {
            if (membership.LeftAtUtc is null)
            {
                throw new BusinessException(
                    "The user is already a member of this group.");
            }

            // Reactivate the existing membership record.
            membership.LeftAtUtc = null;
            membership.JoinedAtUtc = DateTime.UtcNow;
            membership.Role = MemberRole.Member;
        }
        else
        {
            _conversationRepository.AddMember(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversationId,
                UserId = request.UserId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            });
        }

        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId, cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException("Conversation was not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new BusinessException(
                "Members can only be removed from group conversations.");
        }

        await EnsureAdminAsync(conversationId, currentUserId, cancellationToken);

        if (userId == conversation.CreatedByUserId)
        {
            throw new BusinessException(
                "The group creator cannot be removed.");
        }

        var membership = await _conversationRepository.GetMembershipAsync(
            conversationId,
            userId,
            cancellationToken);

        if (membership is null || membership.LeftAtUtc is not null)
        {
            throw new NotFoundException(
                "Active group membership was not found.");
        }

        membership.LeftAtUtc = DateTime.UtcNow;
        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task LeaveConversationAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId, cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException("Conversation was not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new BusinessException(
                "You cannot leave a direct conversation.");
        }

        var membership = await _conversationRepository.GetMembershipAsync(
            conversationId,
            currentUserId,
            cancellationToken);

        if (membership is null || membership.LeftAtUtc is not null)
        {
            throw new BusinessException(
                "You are not an active member of this group.");
        }

        if (membership.Role == MemberRole.Admin)
        {
            var adminCount =
                await _conversationRepository.GetActiveAdminCountAsync(
                    conversationId,
                    cancellationToken);

            if (adminCount <= 1)
            {
                throw new BusinessException(
                    "You cannot leave because you are the last group admin. " +
                    "Assign another admin first.");
            }
        }

        membership.LeftAtUtc = DateTime.UtcNow;
        conversation.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureAdminAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var membership = await _conversationRepository.GetMembershipAsync(
            conversationId,
            userId,
            cancellationToken);

        if (membership is null ||
            membership.LeftAtUtc is not null ||
            membership.Role != MemberRole.Admin)
        {
            throw new ForbiddenException(
                "Only active group admins can perform this operation.");
        }
    }
}
