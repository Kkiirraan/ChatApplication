using ChatApplication.MessageService.Application.DTOs.Users;
using ChatApplication.MessageService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatApplication.MessageService.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<UserResponseDto>>> SearchUsers([FromQuery] string searchTerm, CancellationToken cancellationToken)
    {
        var users = await _userService.SearchUsersAsync(searchTerm, cancellationToken);
        return Ok(users);
    }

}
