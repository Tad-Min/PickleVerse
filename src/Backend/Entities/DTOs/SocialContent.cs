namespace Entities.DTOs;

// DTO là hợp đồng HTTP cho bài đăng, media và tin nhắn: *Input nhận dữ liệu từ client,
// *Item/Receipt/Playback là dữ liệu service trả lại sau khi đã áp dụng quyền và nghiệp vụ.
/// <summary>Contains the returned social items and the cursor for the next page.</summary>
public sealed record SocialPage<T>(IReadOnlyList<T> Items, long? NextBefore);
/// <summary>Describes a post's text, audience, attachment, and excluded viewers.</summary>
public sealed record SocialPostInput(string? Body, string Audience, Guid? MediaId, Guid? ReplayMatchId, Guid[]? Exclude);
/// <summary>Contains a feed item's content, author, attachments, and viewer-specific interaction state.</summary>
public sealed record SocialPostItem(long PostId, Guid AuthorId, string Author, string Body, string Audience,
    bool HasVideo, Guid? ReplayMatchId, DateTime CreatedAt, DateTime? EditedAt, int Likes, int Comments,
    bool Liked, Guid? MediaId, IReadOnlyList<Guid>? Exclude);
/// <summary>Carries text submitted for a social comment.</summary>
public sealed record SocialText(string? Body);
/// <summary>Carries the requested like state for a post.</summary>
public sealed record SocialLikeInput(bool Liked);
/// <summary>Contains a comment's identifier, author, text, and creation time.</summary>
public sealed record SocialCommentItem(long CommentId, Guid AuthorId, string Author, string Body, DateTime CreatedAt);
/// <summary>Identifies a stored social attachment and its byte count.</summary>
public sealed record SocialMediaReceipt(Guid MediaId, long Bytes);
/// <summary>Contains the relative URL issued for authorized video playback.</summary>
public sealed record SocialPlayback(string Path);
/// <summary>Contains the response stream and byte range needed to serve a full or partial video.</summary>
public sealed record SocialVideo(Stream Stream, long Length, long Start, long End, bool Partial, long BytesToSkip);
/// <summary>Binds a video grant to a player, authentication version, and post.</summary>
public sealed record SocialVideoAccess(Guid PlayerId, int AuthVersion, long PostId);
/// <summary>Carries a recipient, client-generated message ID, and message body.</summary>
public sealed record SocialMessageInput(Guid PlayerId, Guid ClientMessageId, string? Body);
/// <summary>Contains a direct message's conversation, sender, timestamp, and contents.</summary>
public sealed record SocialMessageItem(long MessageId, Guid ConversationId, Guid SenderId, string Body, DateTime CreatedAt);
/// <summary>Summarizes a direct conversation, unread count, and current permission to send.</summary>
public sealed record SocialConversationItem(Guid ConversationId, Guid PlayerId, string PlayerName, string LastMessage,
    DateTime UpdatedAt, int Unread, bool CanSend);
/// <summary>Carries the message position through which a conversation should be marked as read.</summary>
public sealed record SocialReadInput(long Through);
/// <summary>Contains the existing conversation ID if one was found.</summary>
public sealed record SocialConversationLookup(Guid? ConversationId);
/// <summary>Contains sender details and text for a real-time direct message notification.</summary>
public sealed record SocialWhisper(Guid SenderId, string Sender, string Body, DateTime SentAt);
