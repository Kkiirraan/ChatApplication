using ChatApplication.MessageService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Interfaces;

public interface IMessageDbContext
{
    DbSet<ChatUser> ChatUsers { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<ConversationMember> ConversationMembers { get; }
    DbSet<ChatRequest> ChatRequests { get; }
    DbSet<Message> Messages { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<MessageReaction> MessageReactions { get; }
    DbSet<MessageReceipt> MessageReceipts { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
