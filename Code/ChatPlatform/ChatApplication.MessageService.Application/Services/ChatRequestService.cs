using ChatApplication.MessageService.Application.DTOs.ChatRequests;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class ChatRequestService : IChatRequestService
{
    private readonly IMessageDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public ChatRequestService(
        IMessageDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<ChatRequestResponseDto> SendRequestAsync(
        CreateChatRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var senderId = _currentUserService.UserId;
        var receiverId = request.ReceiverId;

        if (senderId == receiverId)
        {
            throw new BusinessException(
                "You cannot send a chat request to yourself.");
        }

        var senderExists = await _dbContext.ChatUsers
            .AnyAsync(x => x.Id == senderId && x.IsActive,
                cancellationToken);

        if (!senderExists)
        {
            throw new NotFoundException("Sender was not found.");
        }

        var receiver = await _dbContext.ChatUsers
            .FirstOrDefaultAsync(
                x => x.Id == receiverId && x.IsActive,
                cancellationToken);

        if (receiver is null)
        {
            throw new NotFoundException("Receiver was not found.");
        }

        var existingPendingRequest = await _dbContext.ChatRequests
            .AnyAsync(x =>
                x.Status == ChatRequestStatus.Pending &&
                ((x.SenderId == senderId && x.ReceiverId == receiverId) ||
                 (x.SenderId == receiverId && x.ReceiverId == senderId)),
                cancellationToken);

        if (existingPendingRequest)
        {
            throw new BusinessException(
                "A pending chat request already exists between these users.");
        }

        var alreadyConnected = await _dbContext.Conversations
            .Where(x => x.Type == ConversationType.Direct)
            .AnyAsync(conversation =>
                conversation.Members.Any(m =>
                    m.UserId == senderId && m.LeftAtUtc == null) &&
                conversation.Members.Any(m =>
                    m.UserId == receiverId && m.LeftAtUtc == null),
                cancellationToken);

        if (alreadyConnected)
        {
            throw new BusinessException(
                "A direct conversation already exists between these users.");
        }

        var chatRequest = new ChatRequest
        {
            Id = Guid.NewGuid(),
            SenderId = senderId,
            ReceiverId = receiverId,
            Status = ChatRequestStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.ChatRequests.Add(chatRequest);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(
            chatRequest.Id,
            cancellationToken);
    }

    public async Task<ChatRequestResponseDto> AcceptRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var chatRequest = await _dbContext.ChatRequests
            .FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken);

        if (chatRequest is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (chatRequest.ReceiverId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the receiver can accept this request.");
        }

        if (chatRequest.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "This request is no longer pending.");
        }

        // Check whether a direct conversation already exists.
        var existingConversation = await FindDirectConversationAsync(
            chatRequest.SenderId,
            chatRequest.ReceiverId,
            cancellationToken);

        if (existingConversation is null)
        {
            var conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                Type = ConversationType.Direct,
                CreatedByUserId = chatRequest.SenderId,
                CreatedAtUtc = DateTime.UtcNow
            };

            conversation.Members.Add(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = chatRequest.SenderId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            });

            conversation.Members.Add(new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = chatRequest.ReceiverId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            });

            _dbContext.Conversations.Add(conversation);
        }

        chatRequest.Status = ChatRequestStatus.Accepted;
        chatRequest.RespondedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(requestId, cancellationToken);
    }

    public async Task<ChatRequestResponseDto> RejectRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var chatRequest = await _dbContext.ChatRequests
            .FirstOrDefaultAsync(
                x => x.Id == requestId,
                cancellationToken);

        if (chatRequest is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (chatRequest.ReceiverId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the receiver can reject this request.");
        }

        if (chatRequest.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "This request is no longer pending.");
        }

        chatRequest.Status = ChatRequestStatus.Rejected;
        chatRequest.RespondedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(requestId, cancellationToken);
    }

    public async Task CancelRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var chatRequest = await _dbContext.ChatRequests
            .FirstOrDefaultAsync(
                x => x.Id == requestId,
                cancellationToken);

        if (chatRequest is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (chatRequest.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the sender can cancel this request.");
        }

        if (chatRequest.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "Only pending requests can be cancelled.");
        }

        chatRequest.Status = ChatRequestStatus.Cancelled;
        chatRequest.RespondedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChatRequestResponseDto>> GetPendingRequestsAsync(
            CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var requests = await _dbContext.ChatRequests
            .AsNoTracking()
            .Where(x =>
                x.ReceiverId == currentUserId &&
                x.Status == ChatRequestStatus.Pending)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ChatRequestResponseDto(
                x.Id,
                x.SenderId,
                x.Sender.Username,
                x.ReceiverId,
                x.Receiver.Username,
                x.Status,
                x.CreatedAtUtc,
                x.RespondedAtUtc))
            .ToListAsync(cancellationToken);

        return requests;
    }

    private async Task<Conversation?> FindDirectConversationAsync(
        Guid firstUserId,
        Guid secondUserId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Conversations
            .Where(x => x.Type == ConversationType.Direct)
            .Where(x => x.Members.Any(m =>
                m.UserId == firstUserId && m.LeftAtUtc == null))
            .Where(x => x.Members.Any(m =>
                m.UserId == secondUserId && m.LeftAtUtc == null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<ChatRequestResponseDto> BuildResponseAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var result = await _dbContext.ChatRequests
            .AsNoTracking()
            .Where(x => x.Id == requestId)
            .Select(x => new ChatRequestResponseDto(
                x.Id,
                x.SenderId,
                x.Sender.Username,
                x.ReceiverId,
                x.Receiver.Username,
                x.Status,
                x.CreatedAtUtc,
                x.RespondedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return result ?? throw new NotFoundException(
            "Chat request was not found.");
    }
}
