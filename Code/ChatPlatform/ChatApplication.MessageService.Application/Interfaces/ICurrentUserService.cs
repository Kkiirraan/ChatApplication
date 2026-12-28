namespace ChatApplication.MessageService.Application.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
}
