using ChatApplication.MessageService.Application.DTOs.ChatRequests;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class ChatRequestService : IChatRequestService
{
    private readonly IChatRequestRepository _chatRequestRepository;
    private readonly IUserRepository _userRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public ChatRequestService(
          IChatRequestRepository chatRequestRepository,
          IUserRepository userRepository,
          IConversationRepository conversationRepository,
          IUnitOfWork unitOfWork,
          ICurrentUserService currentUserService)
    {
        _chatRequestRepository = chatRequestRepository;
        _userRepository = userRepository;
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<ChatRequestResponseDto> SendRequestAsync(
    CreateChatRequestDto request,
    CancellationToken cancellationToken)
    {
        var senderId = _currentUserService.UserId;
        var receiverId = request.ReceiverId;

        if (senderId == receiverId)
        {
            throw new BusinessException(
                "You cannot send a chat request to yourself.");
        }

        var sender = await _userRepository.GetByIdAsync(
            senderId, cancellationToken);

        var receiver = await _userRepository.GetByIdAsync(
            receiverId, cancellationToken);

        if (sender is null || !sender.IsActive)
        {
            throw new NotFoundException("Sender account was not found or is inactive.");
        }

        if (receiver is null || !receiver.IsActive)
        {
            throw new NotFoundException("Receiver account was not found or is inactive.");
        }

        var existingRequest =
            await _chatRequestRepository.ExistsPendingRequestAsync(
                senderId,
                receiverId,
                cancellationToken);

        if (existingRequest)
        {
            throw new BusinessException(
                "A pending chat request already exists between these users.");
        }

        var existingConversation =
            await _chatRequestRepository.HasDirectConversationAsync(
                senderId,
                receiverId,
                cancellationToken);

        if (existingConversation)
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

        _chatRequestRepository.Add(chatRequest);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(chatRequest, sender.Username, receiver.Username);
    }

    public async Task<ChatRequestResponseDto> AcceptRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var request = await _chatRequestRepository.GetByIdAsync(
            requestId, cancellationToken);

        if (request is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (request.ReceiverId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the receiver can accept this request.");
        }

        if (request.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "This chat request is no longer pending.");
        }

        var sender = await _userRepository.GetByIdAsync(
            request.SenderId, cancellationToken);

        var receiver = await _userRepository.GetByIdAsync(
            request.ReceiverId, cancellationToken);

        if (sender is null || receiver is null ||
            !sender.IsActive || !receiver.IsActive)
        {
            throw new BusinessException(
                "Both users must have active accounts.");
        }

        // Defensive check in case a conversation was created separately.
        var existingConversation =
            await _chatRequestRepository.HasDirectConversationAsync(
                request.SenderId,
                request.ReceiverId,
                cancellationToken);

        if (!existingConversation)
        {
            var conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                Type = ConversationType.Direct,
                CreatedByUserId = request.SenderId,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            var senderMembership = new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = request.SenderId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            };

            var receiverMembership = new ConversationMember
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = request.ReceiverId,
                Role = MemberRole.Member,
                JoinedAtUtc = DateTime.UtcNow
            };

            _conversationRepository.AddConversation(conversation);
            _conversationRepository.AddMember(senderMembership);
            _conversationRepository.AddMember(receiverMembership);
        }

        request.Status = ChatRequestStatus.Accepted;
        request.RespondedAtUtc = DateTime.UtcNow;

        // One SaveChanges call commits the conversation, memberships
        // and request status together.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(request, sender.Username, receiver.Username);
    }

    public async Task<ChatRequestResponseDto> RejectRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var request = await _chatRequestRepository.GetByIdAsync(
            requestId, cancellationToken);

        if (request is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (request.ReceiverId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the receiver can reject this request.");
        }

        if (request.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "This chat request is no longer pending.");
        }

        request.Status = ChatRequestStatus.Rejected;
        request.RespondedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(
            request,
            request.Sender.Username,
            request.Receiver.Username);
    }

    public async Task CancelRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var request = await _chatRequestRepository.GetByIdAsync(
            requestId, cancellationToken);

        if (request is null)
        {
            throw new NotFoundException("Chat request was not found.");
        }

        if (request.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "Only the sender can cancel this request.");
        }

        if (request.Status != ChatRequestStatus.Pending)
        {
            throw new BusinessException(
                "Only pending requests can be cancelled.");
        }

        request.Status = ChatRequestStatus.Cancelled;
        request.RespondedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<ChatRequestResponseDto>> GetPendingRequestsAsync(
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var requests =
            await _chatRequestRepository.GetPendingRequestsAsync(
                currentUserId,
                cancellationToken);

        return requests.Select(request =>
            MapToResponse(
                request,
                request.Sender.Username,
                request.Receiver.Username))
            .ToList();
    }

    private static ChatRequestResponseDto MapToResponse(
        ChatRequest request,
        string senderUsername,
        string receiverUsername)
    {
        return new ChatRequestResponseDto(
            request.Id,
            request.SenderId,
            senderUsername,
            request.ReceiverId,
            receiverUsername,
            request.Status,
            request.CreatedAtUtc,
            request.RespondedAtUtc);
    }
}
