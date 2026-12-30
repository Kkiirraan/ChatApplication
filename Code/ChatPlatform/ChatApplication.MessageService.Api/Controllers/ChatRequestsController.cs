using ChatApplication.MessageService.Application.DTOs.ChatRequests;
using ChatApplication.MessageService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ChatApplication.MessageService.Api.Controllers;

[ApiController]
[Route("api/chat-requests")]
[Authorize]
public sealed class ChatRequestsController : ControllerBase
{
    private readonly IChatRequestService _chatRequestService;

    public ChatRequestsController(
        IChatRequestService chatRequestService)
    {
        _chatRequestService = chatRequestService;
    }

    // POST: api/chat-requests
    [HttpPost]
    public async Task<ActionResult<ChatRequestResponseDto>> SendRequest([FromBody] CreateChatRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _chatRequestService.SendRequestAsync(request, cancellationToken);
        return Ok(result);
    }

    // GET: api/chat-requests/pending
    [HttpGet("pending")]
    public async Task<ActionResult<List<ChatRequestResponseDto>>> GetPendingRequests(CancellationToken cancellationToken)
    {
        var result = await _chatRequestService.GetPendingRequestsAsync(cancellationToken);

        return Ok(result);
    }

    // POST: api/chat-requests/{requestId}/accept
    [HttpPost("{requestId:guid}/accept")]
    public async Task<ActionResult<ChatRequestResponseDto>> AcceptRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _chatRequestService.AcceptRequestAsync(requestId, cancellationToken);

        return Ok(result);
    }

    // POST: api/chat-requests/{requestId}/reject
    [HttpPost("{requestId:guid}/reject")]
    public async Task<ActionResult<ChatRequestResponseDto>> RejectRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _chatRequestService.RejectRequestAsync(requestId, cancellationToken);

        return Ok(result);
    }

    // POST: api/chat-requests/{requestId}/cancel
    [HttpPost("{requestId:guid}/cancel")]
    public async Task<IActionResult> CancelRequest(Guid requestId, CancellationToken cancellationToken)
    {
        await _chatRequestService.CancelRequestAsync(requestId, cancellationToken);

        return NoContent();
    }
}
