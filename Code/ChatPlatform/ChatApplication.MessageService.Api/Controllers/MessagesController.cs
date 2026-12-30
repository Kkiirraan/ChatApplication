using ChatApplication.MessageService.Application.DTOs.Messages;
using ChatApplication.MessageService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ChatApplication.MessageService.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class MessagesController : ControllerBase
{
    private readonly IMessageService _messageService;

    public MessagesController(IMessageService messageService)
    {
        _messageService = messageService;
    }

    // POST: api/conversations/{conversationId}/messages
    [HttpPost("conversations/{conversationId:guid}/messages")]
    public async Task<ActionResult<MessageResponseDto>> SendMessage(Guid conversationId, [FromBody] SendMessageDto request, CancellationToken cancellationToken)
    {
        // The conversation ID comes from the route.
        // Do not allow a different ID in the body.
        if (request.ConversationId != conversationId)
        {
            return BadRequest(
                "Conversation ID in the route and request body must match.");
        }

        var result = await _messageService.SendMessageAsync(request, cancellationToken);

        return Ok(result);
    }

    // GET: api/conversations/{conversationId}/messages
    [HttpGet("conversations/{conversationId:guid}/messages")]
    public async Task<ActionResult<List<MessageResponseDto>>> GetMessages(Guid conversationId, [FromQuery] DateTime? beforeSentAtUtc,[FromQuery] Guid? beforeMessageId, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        var result = await _messageService.GetMessagesAsync(conversationId, beforeSentAtUtc, beforeMessageId, pageSize, cancellationToken);

        return Ok(result);
    }

    // PUT: api/messages/{messageId}
    [HttpPut("messages/{messageId:guid}")]
    public async Task<ActionResult<MessageResponseDto>> EditMessage(Guid messageId, [FromBody] EditMessageDto request, CancellationToken cancellationToken)
    {
        var result = await _messageService.EditMessageAsync(messageId, request, cancellationToken);

        return Ok(result);
    }

    // DELETE: api/messages/{messageId}
    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid messageId, CancellationToken cancellationToken)
    {
        await _messageService.DeleteMessageAsync(messageId, cancellationToken);

        return NoContent();
    }

    // POST: api/messages/forward
    [HttpPost("messages/forward")]
    public async Task<ActionResult<MessageResponseDto>> ForwardMessage([FromBody] ForwardMessageDto request, CancellationToken cancellationToken)
    {
        var result = await _messageService.ForwardMessageAsync(request, cancellationToken);

        return Ok(result);
    }

    // POST: api/messages/{messageId}/reactions
    [HttpPost("messages/{messageId:guid}/reactions")]
    public async Task<IActionResult> AddReaction(Guid messageId, [FromBody] AddReactionDto request, CancellationToken cancellationToken)
    {
        if (request.MessageId != messageId)
        {
            return BadRequest(
                "Message ID in the route and request body must match.");
        }

        await _messageService.AddReactionAsync(request, cancellationToken);

        return NoContent();
    }

    // DELETE: api/messages/{messageId}/reactions
    [HttpDelete("messages/{messageId:guid}/reactions")]
    public async Task<IActionResult> RemoveReaction(Guid messageId, CancellationToken cancellationToken)
    {
        await _messageService.RemoveReactionAsync(messageId, cancellationToken);

        return NoContent();
    }

    // POST: api/messages/read
    [HttpPost("messages/read")]
    public async Task<IActionResult> MarkMessageRead([FromBody] MarkMessageReadDto request, CancellationToken cancellationToken)
    {
        await _messageService.MarkMessageReadAsync(request, cancellationToken);

        return NoContent();
    }
}
