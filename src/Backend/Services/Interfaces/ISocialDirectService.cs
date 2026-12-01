using Entities.DTOs;

namespace Services.Interfaces;

// Hợp đồng cho hộp thư/tin nhắn riêng. Luồng Send lưu tin trước rồi phát notification;
// Whisper là thông báo realtime không tạo bản ghi lịch sử.
public interface ISocialDirectService
{
    /// <summary>Return a page of the player's conversations and unread counts.</summary>
    Task<IReadOnlyList<SocialConversationItem>> Inbox(Guid player, int offset);
    /// <summary>Return the existing direct conversation ID for the player and recipient if allowed.</summary>
    Task<Guid?> Conversation(Guid player, Guid recipient);
    /// <summary>Return a page of messages from a conversation the player belongs to.</summary>
    Task<SocialPage<SocialMessageItem>> History(Guid player, Guid conversation, long? before);
    /// <summary>Advance the player's read marker through the specified message in their conversation.</summary>
    Task MarkRead(Guid player, Guid conversation, long through);
    /// <summary>Persist a direct message once per client message ID and notify the participants.</summary>
    Task<SocialMessageItem> Send(Guid player, SocialMessageInput input);
    /// <summary>Send an authorized direct whisper through the real-time notification channel.</summary>
    Task Whisper(Guid player, Guid recipient, string? body);
}

public interface ISocialEvents
{
    /// <summary>Notify a player that a persisted direct message is available.</summary>
    Task Message(Guid recipient, SocialMessageItem message);
    /// <summary>Deliver a direct whisper to the recipient's active connections.</summary>
    Task Whisper(Guid sender, Guid recipient, SocialWhisper message);
}
