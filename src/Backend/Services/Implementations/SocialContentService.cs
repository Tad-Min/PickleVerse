using Entities.DTOs;
using Entities.Exceptions;
using Entities.Game;
using Entities.Models;
using PickleVerse.Replays;
using Repositories.UnitOfWork;
using Services.Interfaces;

namespace Services.Implementations;

// Nơi áp dụng quyền và nghiệp vụ cho feed, bài đăng, like/comment và media/replay đính kèm.
// Service dùng IUnitOfWork để đọc/ghi dữ liệu qua GameRepository trong transaction phù hợp.
/// <summary>Applies access rules to posts, reactions, comments, and attached media or replays.</summary>
public sealed class SocialContentService(IUnitOfWork unit, IMatchReplayService replays, TimeProvider clock) : ISocialContentService
{
    /// <summary>Construct the not-found error for a missing or inaccessible social post.</summary>
    static NotFoundException Missing() => new("Không tìm thấy bài đăng.");
    /// <summary>Load the post only if it is visible to the requesting player.</summary>
    async Task<SocialPost> View(Guid viewer, long postId)
        => await unit.Game.VisiblePost(viewer, postId) ?? throw Missing();
    // Repo áp dụng audience, quan hệ bạn bè, block và danh sách loại trừ rồi phân trang theo cursor.
    /// <summary>Read a page of posts visible to the requesting player.</summary>
    public Task<SocialPage<SocialPostItem>> Feed(Guid viewer, long? before) => unit.Game.Feed(viewer, before ?? long.MaxValue);

    // Tạo/sửa đi chung một transaction: kiểm tra audience/nội dung, chủ sở hữu và attachment,
    // lưu bài + danh sách loại trừ, rồi dựng DTO feed trả về.
    /// <summary>Validate the text, audience, and attachment before creating or editing the player's post.</summary>
    public async Task<SocialPostItem> Save(Guid actor, long? postId, SocialPostInput input)
    {
        string body = (input.Body ?? "").Trim();
        var excluded = (input.Exclude ?? []).Distinct().ToArray();
        if (input.Audience is not ("community" or "private" or "friends" or "friends_except")
            || body.Length > 2000 || body.Length == 0 && input.MediaId == null && input.ReplayMatchId == null
            || excluded.Length > 200 || excluded.Contains(actor) || input.Audience != "friends_except" && excluded.Length != 0)
            throw new BadRequestException("Kiểm tra nội dung hoặc quyền xem bài đăng.");
        await using var transaction = await unit.Game.BeginTransactionAsync();
        if (postId.HasValue) await LockPost(postId.Value);
        var post = postId.HasValue ? await unit.Game.OwnedPost(actor, postId.Value) ?? throw Missing()
            : new SocialPost { AuthorId = actor, CreatedAt = clock.GetUtcNow().UtcDateTime };
        if (excluded.Length > 0 && !await unit.Game.PostExclusionTargetsExist(excluded))
            throw new BadRequestException("Danh sách ngoại trừ chứa người chơi không hợp lệ.");
        if (input.ReplayMatchId.HasValue && input.ReplayMatchId != post.ReplayMatchId)
        {
            var replay = await replays.Read(actor, input.ReplayMatchId.Value);
            if (!replay.complete) throw new BadRequestException("Replay đang được hoàn thiện.");
        }
        foreach (var mediaId in new[] { post.MediaId, input.MediaId }.OfType<Guid>().Distinct().Order())
            await unit.Game.Lock("social-media:" + mediaId);
        if (input.MediaId.HasValue && input.MediaId != post.MediaId)
        {
            var media = await unit.Game.SocialMediaById(input.MediaId.Value);
            if (media == null || media.OwnerId != actor || media.Deleted || !media.Ready ||
                await unit.Game.MediaUsed(media.MediaId, post.PostId))
                throw new BadRequestException("Video chưa sẵn sàng hoặc không thuộc bài đăng.");
        }
        if (post.MediaId.HasValue && post.MediaId != input.MediaId)
            await RetireMedia(post.MediaId.Value);
        post.Body = body;
        post.Audience = input.Audience;
        post.MediaId = input.MediaId;
        post.ReplayMatchId = input.ReplayMatchId;
        if (postId.HasValue) post.EditedAt = clock.GetUtcNow().UtcDateTime;
        else unit.Game.AddSocialPost(post);
        await unit.SaveChangesAsync();
        await unit.Game.SetPostExclusions(post.PostId, excluded);
        await unit.SaveChangesAsync();
        var result = await unit.Game.PostItem(actor, post.PostId);
        await transaction.CommitAsync();
        return result;
    }

    /// <summary>Acquire the transaction lock for a particular social post.</summary>
    Task LockPost(long postId) => unit.Game.Lock("social-post:" + postId);
    /// <summary>Acquire the transaction lock for a particular media asset.</summary>
    async Task<SocialMedia?> LockMedia(Guid id)
    {
        await unit.Game.Lock("social-media:" + id);
        return await unit.Game.SocialMediaById(id);
    }
    /// <summary>Mark a detached media asset for eventual cleanup.</summary>
    async Task RetireMedia(Guid id)
    {
        var media = await LockMedia(id);
        if (media != null) media.Deleted = true;
    }

    // Xóa bài trong transaction; media gắn với bài được đánh dấu Deleted để cleanup xóa object an toàn sau.
    /// <summary>Remove a post owned by the player and retire any detached media.</summary>
    public async Task Delete(Guid actor, long postId)
    {
        await using var transaction = await unit.Game.BeginTransactionAsync();
        await LockPost(postId);
        var post = await unit.Game.OwnedPost(actor, postId) ?? throw Missing();
        if (post.MediaId.HasValue) await RetireMedia(post.MediaId.Value);
        unit.Game.RemoveSocialPost(post);
        await unit.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    // Dùng chung cho like/comment/delete-comment: khóa bài, xác nhận actor nhìn thấy bài,
    // và khóa liên quan để quyền bạn bè/block không đổi giữa lúc kiểm tra và cập nhật.
    /// <summary>Lock the post and verify the actor can interact with it.</summary>
    async Task<SocialPost> LockInteraction(Guid actor, long postId)
    {
        await LockPost(postId);
        var post = await View(actor, postId);
        if (post.AuthorId == actor) return post;
        await unit.Game.LockPlayers(actor, post.AuthorId);
        return await View(actor, postId);
    }

    // Upsert trạng thái like trong transaction, sau đó trả lại post item mới với tổng like và trạng thái của viewer.
    /// <summary>Set or remove the acting player's like on an accessible post.</summary>
    public async Task<SocialPostItem> Like(Guid actor, long postId, bool liked)
    {
        await using var transaction = await unit.Game.BeginTransactionAsync();
        await LockInteraction(actor, postId);
        await unit.Game.SetPostLike(postId, actor, liked);
        await unit.SaveChangesAsync();
        var result = await unit.Game.PostItem(actor, postId);
        await transaction.CommitAsync();
        return result;
    }

    // Kiểm tra visibility trước khi repository lấy trang comment theo cursor.
    /// <summary>Read a page of comments for a post that the viewer can access.</summary>
    public async Task<SocialPage<SocialCommentItem>> Comments(Guid viewer, long postId, long? before)
    {
        await View(viewer, postId);
        return await unit.Game.PostComments(viewer, postId, before ?? long.MaxValue);
    }

    // Chuẩn hóa giới hạn text, kiểm tra quyền tương tác, lưu comment rồi trả DTO vừa tạo.
    /// <summary>Validate and store a comment on a post that the actor can access.</summary>
    public async Task<SocialCommentItem> Comment(Guid actor, long postId, string? body)
    {
        var text = SocialDirectService.MessageText(body);
        await using var transaction = await unit.Game.BeginTransactionAsync();
        await LockInteraction(actor, postId);
        var row = new SocialPostComment { AuthorId = actor, PostId = postId, Body = text, CreatedAt = clock.GetUtcNow().UtcDateTime };
        unit.Game.AddPostComment(row);
        await unit.SaveChangesAsync();
        var name = await unit.Game.PlayerName(actor);
        await transaction.CommitAsync();
        return new(row.CommentId, actor, name ?? "", text, row.CreatedAt);
    }

    /// <summary>Remove a comment after checking the caller's authority over it.</summary>
    public async Task DeleteComment(Guid actor, long postId, long commentId)
    {
        await using var transaction = await unit.Game.BeginTransactionAsync();
        var post = await LockInteraction(actor, postId);
        await unit.Game.RemovePostComment(actor, post, commentId);
        await transaction.CommitAsync();
    }

    // Quyền phát replay/video bắt đầu từ post visible; sau đó replay service/media service
    // kiểm tra tiếp quyền trên tài nguyên và trả manifest, chunk hoặc media ID tương ứng.
    /// <summary>Load the attached replay manifest after checking post visibility.</summary>
    public async Task<ReplayMetadata> Replay(Guid viewer, long postId)
    {
        var post = await View(viewer, postId);
        return await replays.Read(post.AuthorId, post.ReplayMatchId ?? throw Missing());
    }
    /// <summary>Load a chunk of the post's attached replay for an authorized viewer.</summary>
    public async Task<ReplayChunkUpload> ReplayChunk(Guid viewer, long postId, int index)
    {
        var post = await View(viewer, postId);
        return await replays.Chunk(post.AuthorId, post.ReplayMatchId ?? throw Missing(), index);
    }
    /// <summary>Find the video metadata attached to a post the requesting player can view.</summary>
    public async Task<Guid> VideoMedia(Guid viewer, long postId) => (await View(viewer, postId)).MediaId ?? throw Missing();
}
