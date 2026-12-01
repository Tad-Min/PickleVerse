using Entities.DTOs;
using Entities.Game;
using PickleVerse.Replays;

namespace Services.Interfaces;

// Hợp đồng nghiệp vụ cho nội dung bài đăng: controller gọi feed/CRUD/interactions,
// còn service thực thi quyền xem và phối hợp GameRepository/replay service.
public interface ISocialContentService
{
    /// <summary>Read a page of posts visible to the requesting player.</summary>
    Task<SocialPage<SocialPostItem>> Feed(Guid viewer, long? before);
    /// <summary>Validate the text, audience, and attachment before creating or editing the player's post.</summary>
    Task<SocialPostItem> Save(Guid actor, long? postId, SocialPostInput input);
    /// <summary>Remove a post owned by the player and retire any detached media.</summary>
    Task Delete(Guid actor, long postId);
    /// <summary>Set or remove the acting player's like on an accessible post.</summary>
    Task<SocialPostItem> Like(Guid actor, long postId, bool liked);
    /// <summary>Read a page of comments for a post that the viewer can access.</summary>
    Task<SocialPage<SocialCommentItem>> Comments(Guid viewer, long postId, long? before);
    /// <summary>Validate and store a comment on a post that the actor can access.</summary>
    Task<SocialCommentItem> Comment(Guid actor, long postId, string? body);
    /// <summary>Remove a comment after checking the caller's authority over it.</summary>
    Task DeleteComment(Guid actor, long postId, long commentId);
    /// <summary>Load the attached replay manifest after checking post visibility.</summary>
    Task<ReplayMetadata> Replay(Guid viewer, long postId);
    /// <summary>Load a chunk of the post's attached replay for an authorized viewer.</summary>
    Task<ReplayChunkUpload> ReplayChunk(Guid viewer, long postId, int index);
    /// <summary>Find the video metadata attached to a post the requesting player can view.</summary>
    Task<Guid> VideoMedia(Guid viewer, long postId);
}
