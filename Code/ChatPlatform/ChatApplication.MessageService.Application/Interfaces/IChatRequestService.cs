using ChatApplication.MessageService.Application.DTOs.ChatRequests;

namespace ChatApplication.MessageService.Application.Interfaces;

public interface IChatRequestService
{
    Task<ChatRequestResponseDto> SendRequestAsync(CreateChatRequestDto request, CancellationToken cancellationToken = default);

    Task<ChatRequestResponseDto> AcceptRequestAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task<ChatRequestResponseDto> RejectRequestAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task CancelRequestAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatRequestResponseDto>> GetPendingRequestsAsync(CancellationToken cancellationToken = default);
}
