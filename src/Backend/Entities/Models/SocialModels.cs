namespace Entities.Models;

// Các entity dưới đây là dữ liệu bền vững của social: bài đăng và quyền xem,
// lượt thích/bình luận, media đính kèm, cùng hội thoại và tin nhắn trực tiếp.
public sealed class SocialMedia
{
    public Guid MediaId { get; set; }
    public Guid OwnerId { get; set; }
    public long Bytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool Ready { get; set; }
    public bool Deleted { get; set; }
}

// Bản ghi bài đăng giữ nội dung và các tham chiếu; audience/exclusion quyết định ai được xem.
public sealed class SocialPost
{
    public long PostId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public string Audience { get; set; } = "";
    public Guid? MediaId { get; set; }
    public Guid? ReplayMatchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
}

/// <summary>Identifies a player excluded from the audience of a specific post.</summary>
public sealed record SocialPostExclusion(long PostId, Guid PlayerId);
/// <summary>Identifies a player's like on a specific post.</summary>
public sealed record SocialPostLike(long PostId, Guid PlayerId);

// Bình luận thuộc một post và một tác giả; quyền xóa được service kiểm tra theo tác giả/chủ post.
public sealed class SocialPostComment
{
    public long CommentId { get; set; }
    public long PostId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

// Hội thoại lưu hai thành viên; vị trí đã đọc của mỗi người được lưu riêng ở SocialConversationMember.
public sealed class SocialConversation
{
    public Guid ConversationId { get; set; }
    public Guid FirstPlayerId { get; set; }
    public Guid SecondPlayerId { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class SocialConversationMember
{
    public Guid ConversationId { get; set; }
    public Guid PlayerId { get; set; }
    public long ReadThrough { get; set; }
}

// Tin nhắn thuộc hội thoại và có client ID để nhận diện retry khi client gửi lại yêu cầu.
public sealed class SocialMessage
{
    public long MessageId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public Guid ClientMessageId { get; set; }
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
