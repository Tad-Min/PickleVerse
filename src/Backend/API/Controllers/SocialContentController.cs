using System.Security.Claims;
using Entities.DTOs;
using Entities.DTOs.Common;
using Entities.Game;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse.Replays;
using Services.Implementations;
using Services.Interfaces;

namespace API.Controllers;

// Cửa vào HTTP cho nội dung xã hội. ID người thao tác luôn lấy từ JWT;
// controller định tuyến từng yêu cầu sang service bài đăng, media hoặc tin nhắn trực tiếp,
// còn quyền truy cập và ghi dữ liệu được kiểm tra ở service/repository.
/// <summary>Exposes the social feed, media, comments, and direct messages.</summary>
[ApiController, Authorize]
[Route("api/Game/social")]
public sealed class SocialContentController(ISocialContentService content, ISocialDirectService direct,
    ISocialMediaService media, ISocialSessionService sessions, IAuthService auth) : ControllerBase
{
    Guid Player => User.GetPlayerId();

    // Đọc feed theo cursor: service/repository chỉ trả những bài mà Player có quyền xem.
    /// <summary>Return the signed-in player's visible post feed before the optional cursor.</summary>
    [HttpGet("posts")]
    public Task<SocialPage<SocialPostItem>> Feed(long? before) => content.Feed(Player, before);
    // Create và Edit cùng đi qua Save; postId null là tạo mới, có giá trị là sửa bài của chính chủ.
    /// <summary>Publish a new social post on behalf of the signed-in player.</summary>
    [HttpPost("posts")]
    public Task<SocialPostItem> Create(SocialPostInput input) => content.Save(Player, null, input);
    /// <summary>Apply the player's edits to the specified social post.</summary>
    [HttpPut("posts/{post:long}")]
    public Task<SocialPostItem> Edit(long post, SocialPostInput input) => content.Save(Player, post, input);
    /// <summary>Delete the specified social post and acknowledge the change.</summary>
    [HttpDelete("posts/{post:long}")]
    public async Task<ApiResponse> Delete(long post)
    {
        // Service xác nhận chủ sở hữu, xóa bài và đánh dấu media tách rời để dọn sau.
        await content.Delete(Player, post);
        return ApiResponse.SuccessResponse();
    }
    // Like là trạng thái bật/tắt do client gửi; phản hồi là bài đã cập nhật để UI đồng bộ ngay.
    /// <summary>Set or clear the player's like on the specified post.</summary>
    [HttpPut("posts/{post:long}/like")]
    public Task<SocialPostItem> Like(long post, SocialLikeInput input) => content.Like(Player, post, input.Liked);
    // Trước khi đọc comment, service kiểm tra bài vẫn hiển thị với người xem hiện tại.
    /// <summary>Return a page of the specified post's comments before the optional cursor.</summary>
    [HttpGet("posts/{post:long}/comments")]
    public Task<SocialPage<SocialCommentItem>> Comments(long post, long? before) => content.Comments(Player, post, before);
    // Nội dung comment được kiểm tra/chuẩn hóa ở service rồi lưu vào socialpostcomments.
    /// <summary>Add the player's comment to the specified visible post.</summary>
    [HttpPost("posts/{post:long}/comments")]
    public Task<SocialCommentItem> Comment(long post, SocialText input) => content.Comment(Player, post, input.Body);
    // Chỉ tác giả comment hoặc chủ bài được xóa; controller trả envelope thành công sau khi service hoàn tất.
    /// <summary>Remove a comment after checking the caller's authority over it.</summary>
    [HttpDelete("posts/{post:long}/comments/{comment:long}")]
    public async Task<ApiResponse> DeleteComment(long post, long comment)
    {
        await content.DeleteComment(Player, post, comment);
        return ApiResponse.SuccessResponse();
    }
    // Replay đi qua cùng quy tắc visibility của bài đăng rồi gọi replay service bằng chủ bài làm người sở hữu.
    /// <summary>Return the manifest of the replay attached to a visible social post.</summary>
    [HttpGet("posts/{post:long}/replay")]
    public Task<ReplayMetadata> Replay(long post) => content.Replay(Player, post);
    /// <summary>Return an indexed chunk of the replay attached to a visible social post.</summary>
    [HttpGet("posts/{post:long}/replay/chunks/{index:int}")]
    public Task<ReplayChunkUpload> Chunk(long post, int index) => content.ReplayChunk(Player, post, index);

    // Endpoint chỉ nhận MP4; media service kiểm tra dung lượng/nội dung, lưu object và metadata,
    // sau đó trả MediaId để client gắn video vào bài đăng.
    /// <summary>Accept an MP4 upload and pass its body to the social media service for validation and storage.</summary>
    [HttpPost("video"), RequestSizeLimit(SocialMediaService.MaxVideoBytes)]
    public Task<SocialMediaReceipt> Upload(CancellationToken cancellation)
    {
        if (!string.Equals(Request.ContentType, "video/mp4", StringComparison.OrdinalIgnoreCase))
            throw new Entities.Exceptions.AppException("Chọn tệp MP4.", System.Net.HttpStatusCode.UnsupportedMediaType);
        return media.Upload(Player, Request.Body, Request.ContentLength ?? 0, cancellation);
    }

    // Tạo mã phát ngắn hạn gắn với player, auth_version và post; URL này dùng cho playback tiếp theo.
    /// <summary>Issue a short-lived playback grant for the given post and authenticated session.</summary>
    [HttpPost("posts/{post:long}/video-playback")]
    public async Task<SocialPlayback> Playback(long post)
    {
        await content.VideoMedia(Player, post);
        var token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        await sessions.GrantVideo(token, new(Player, int.Parse(User.FindFirstValue("auth_version")!), post));
        return new($"api/Game/social/posts/{post}/video?playback={token}");
    }

    // Video có thể gọi bằng JWT hoặc grant ngắn hạn. Sau khi xác nhận quyền xem,
    // media service mở object và endpoint stream toàn file hoặc byte range theo yêu cầu.
    /// <summary>Stream the authorized post video or return its headers, honoring a valid byte range.</summary>
    [AllowAnonymous, AcceptVerbs("GET", "HEAD", Route = "posts/{post:long}/video")]
    public async Task Video(long post, string? playback, CancellationToken cancellation)
    {
        Guid viewer;
        if (User.Identity?.IsAuthenticated == true) viewer = Player;
        else
        {
            var grant = playback is { Length: 48 } && playback.All(Uri.IsHexDigit) ? await sessions.ReadVideoGrant(playback) : null;
            if (grant == null || grant.PostId != post || !await auth.ValidateSessionAsync(grant.PlayerId, grant.AuthVersion))
                throw new Entities.Exceptions.AppException("Phiên phát video đã hết hiệu lực.", System.Net.HttpStatusCode.Unauthorized);
            viewer = grant.PlayerId;
        }
        var source = await media.Open(viewer, post, Request.Headers.Range.ToString(), cancellation);
        await using var stream = source.Stream;
        Response.ContentType = "video/mp4";
        Response.ContentLength = source.End - source.Start + 1;
        Response.Headers.AcceptRanges = "bytes";
        Response.Headers.CacheControl = "private, no-store";
        if (source.Partial)
        {
            Response.StatusCode = StatusCodes.Status206PartialContent;
            Response.Headers.ContentRange = $"bytes {source.Start}-{source.End}/{source.Length}";
        }
        if (HttpMethods.IsHead(Request.Method)) return;
        if (!source.Partial)
        {
            await stream.CopyToAsync(Response.Body, cancellation);
            return;
        }
        // Some S3-compatible services return the entire object even when requested with Range.
        byte[] buffer = new byte[64 * 1024];
        long skip = source.BytesToSkip;
        while (skip > 0)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(0, (int)Math.Min(skip, buffer.Length)), cancellation);
            if (read == 0) throw new EndOfStreamException();
            skip -= read;
        }
        long remaining = source.End - source.Start + 1;
        while (remaining > 0)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(0, (int)Math.Min(remaining, buffer.Length)), cancellation);
            if (read == 0) throw new EndOfStreamException();
            await Response.Body.WriteAsync(buffer.AsMemory(0, read), cancellation);
            remaining -= read;
        }
    }

    // Từ đây các route chuyển sang ISocialDirectService: hộp thư, hội thoại, lịch sử,
    // đánh dấu đã đọc và gửi tin nhắn riêng; đó là luồng riêng với feed bài đăng.
    /// <summary>Return a page of the signed-in player's direct conversations.</summary>
    [HttpGet("conversations")]
    public Task<IReadOnlyList<SocialConversationItem>> Inbox(int offset = 0) => direct.Inbox(Player, offset);
    /// <summary>Look up the player's direct conversation with the requested account.</summary>
    [HttpGet("conversation")]
    // Tra cứu ID hội thoại hiện có giữa Player và người nhận; service chuẩn hóa thứ tự hai ID.
    public async Task<SocialConversationLookup> Conversation(Guid player) => new(await direct.Conversation(Player, player));
    /// <summary>Return a page of messages in the conversation before the optional cursor.</summary>
    [HttpGet("conversations/{conversation:guid}/messages")]
    // Service xác minh tư cách thành viên rồi lấy trang tin nhắn trước cursor.
    public Task<SocialPage<SocialMessageItem>> Messages(Guid conversation, long? before) => direct.History(Player, conversation, before);
    /// <summary>Advance the player's read position in the specified conversation.</summary>
    [HttpPut("conversations/{conversation:guid}/read")]
    public async Task<ApiResponse> Read(Guid conversation, SocialReadInput input)
    {
        // Service xác minh player là thành viên và message mốc thuộc đúng hội thoại trước khi cập nhật readThrough.
        await direct.MarkRead(Player, conversation, input.Through);
        return ApiResponse.SuccessResponse();
    }
    /// <summary>Send a message on behalf of the signed-in player.</summary>
    [HttpPost("messages")]
    // Tin nhắn được lưu trước; sau commit service mới phát notification realtime cho người nhận.
    public Task<SocialMessageItem> Send(SocialMessageInput input) => direct.Send(Player, input);
}
