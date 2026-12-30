using ChatApplication.MessageService.Application.DTOs.Conversations;
using ChatApplication.MessageService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ChatApplication.MessageService.Api.Controllers;

[ApiController]
[Route("api/conversations")]
[Authorize]
public sealed class ConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;

    public ConversationsController(
        IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    // POST: api/conversations/groups
    [HttpPost("groups")]
    public async Task<ActionResult<ConversationResponseDto>> CreateGroup([FromBody] CreateGroupConversationDto request, CancellationToken cancellationToken)
    {
        var result = await _conversationService.CreateGroupAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetConversation), new { conversationId = result.Id }, result);
    }

    // GET: api/conversations
    [HttpGet]
    public async Task<ActionResult<List<ConversationResponseDto>>> GetMyConversations( CancellationToken cancellationToken)
    {
        var result = await _conversationService.GetMyConversationsAsync(cancellationToken);

        return Ok(result);
    }

    // GET: api/conversations/{conversationId}
    [HttpGet("{conversationId:guid}")]
    public async Task<ActionResult<ConversationResponseDto>> GetConversation(Guid conversationId, CancellationToken cancellationToken)
    {
        var result = await _conversationService.GetConversationAsync(conversationId, cancellationToken);

        return Ok(result);
    }

    // POST: api/conversations/{conversationId}/members
    [HttpPost("{conversationId:guid}/members")]
    public async Task<IActionResult> AddMember(Guid conversationId, [FromBody] AddConversationMemberDto request, CancellationToken cancellationToken)
    {
        await _conversationService.AddMemberAsync(conversationId, request, cancellationToken);

        return NoContent();
    }

    // DELETE: api/conversations/{conversationId}/members/{userId}
    [HttpDelete("{conversationId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid conversationId, Guid userId, CancellationToken cancellationToken)
    {
        await _conversationService.RemoveMemberAsync(conversationId, userId, cancellationToken);

        return NoContent();
    }

    // POST: api/conversations/{conversationId}/leave
    [HttpPost("{conversationId:guid}/leave")]
    public async Task<IActionResult> LeaveConversation( Guid conversationId, CancellationToken cancellationToken)
    {
        await _conversationService.LeaveConversationAsync(conversationId, cancellationToken);

        return NoContent();
    }
}
