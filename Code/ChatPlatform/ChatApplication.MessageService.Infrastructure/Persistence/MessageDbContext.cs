using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Infrastructure.Persistence;

public class MessageDbContext : DbContext, IMessageDbContext
{
    public MessageDbContext(DbContextOptions<MessageDbContext> options) : base(options)
    {
    }

    public DbSet<ChatUser> ChatUsers => Set<ChatUser>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
    public DbSet<ChatRequest> ChatRequests => Set<ChatRequest>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();
    public DbSet<MessageReceipt> MessageReceipts => Set<MessageReceipt>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureChatUser(modelBuilder);

        ConfigureConversation(modelBuilder);

        ConfigureConversationMember(modelBuilder);

        ConfigureChatRequest(modelBuilder);

        ConfigureMessage(modelBuilder);

        ConfigureAttachment(modelBuilder);

        ConfigureMessageReaction(modelBuilder);

        ConfigureMessageReceipt(modelBuilder);
    }
    private static void ConfigureChatUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChatUser>(entity =>
        {
            entity.ToTable("ChatUsers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Username)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.ProfileImageUrl)
                .HasMaxLength(2048);

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.HasIndex(x => x.Username);
        });
    }

    private static void ConfigureConversation(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.ToTable("Conversations");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Type)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(200);

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.Property(x => x.UpdatedAtUtc)
                .HasColumnType("datetime2");

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.CreatedAtUtc);
        });
    }

    private static void ConfigureConversationMember(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConversationMember>(entity =>
        {
            entity.ToTable("ConversationMembers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Role)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.JoinedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.Property(x => x.LeftAtUtc)
                .HasColumnType("datetime2");

            entity.HasOne(x => x.Conversation)
                .WithMany(x => x.Members)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany(x => x.ConversationMemberships)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // One membership record per user per conversation.
            entity.HasIndex(x => new
            {
                x.ConversationId,
                x.UserId
            })
                .IsUnique();

            entity.HasIndex(x => new
            {
                x.UserId,
                x.LeftAtUtc
            });
        });
    }

    private static void ConfigureChatRequest(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChatRequest>(entity =>
        {
            entity.ToTable("ChatRequests");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.Property(x => x.RespondedAtUtc)
                .HasColumnType("datetime2");

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.ReceiverId,
                x.Status,
                x.CreatedAtUtc
            });

            entity.HasIndex(x => new
            {
                x.SenderId,
                x.ReceiverId,
                x.Status
            });
        });
    }

    private static void ConfigureMessage(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("Messages");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Type)
                .HasConversion<int>()
                .IsRequired();

            // Allows encrypted payloads of varying sizes.
            entity.Property(x => x.Content)
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.SentAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.Property(x => x.EditedAtUtc)
                .HasColumnType("datetime2");

            entity.Property(x => x.DeletedAtUtc)
                .HasColumnType("datetime2");

            entity.HasOne(x => x.Conversation)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Reply relationship: Message -> Message.
            entity.HasOne(x => x.ReplyToMessage)
                .WithMany(x => x.Replies)
                .HasForeignKey(x => x.ReplyToMessageId)
                .OnDelete(DeleteBehavior.NoAction);

            // Forward relationship: Message -> original Message.
            entity.HasOne(x => x.ForwardedFromMessage)
                .WithMany()
                .HasForeignKey(x => x.ForwardedFromMessageId)
                .OnDelete(DeleteBehavior.NoAction);

            // Used for conversation message history and pagination.
            entity.HasIndex(x => new
            {
                x.ConversationId,
                x.SentAtUtc,
                x.Id
            });

            entity.HasIndex(x => new
            {
                x.SenderId,
                x.SentAtUtc
            });
        });
    }

    private static void ConfigureAttachment(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.ToTable("Attachments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.FileName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.ContentType)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.StorageKey)
                .HasMaxLength(512)
                .IsRequired();

            entity.Property(x => x.FileSize)
                .IsRequired();

            entity.Property(x => x.UploadedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.HasOne(x => x.Message)
                .WithMany(x => x.Attachments)
                .HasForeignKey(x => x.MessageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.MessageId);
        });
    }

    private static void ConfigureMessageReaction(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MessageReaction>(entity =>
        {
            entity.ToTable("MessageReactions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ReactionType)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();

            entity.HasOne(x => x.Message)
                .WithMany(x => x.Reactions)
                .HasForeignKey(x => x.MessageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // One current reaction per user per message.
            entity.HasIndex(x => new
            {
                x.MessageId,
                x.UserId
            }).IsUnique();
        });
    }

    private static void ConfigureMessageReceipt(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MessageReceipt>(entity =>
        {
            entity.ToTable("MessageReceipts");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.DeliveredAtUtc)
                .HasColumnType("datetime2");

            entity.Property(x => x.ReadAtUtc)
                .HasColumnType("datetime2");

            entity.HasOne(x => x.Message)
                .WithMany(x => x.Receipts)
                .HasForeignKey(x => x.MessageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<ChatUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // One receipt per recipient per message.
            entity.HasIndex(x => new
            {
                x.MessageId,
                x.UserId
            }).IsUnique();
        });
    }
 }
