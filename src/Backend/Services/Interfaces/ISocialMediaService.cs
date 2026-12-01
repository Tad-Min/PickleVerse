using Entities.DTOs;

namespace Services.Interfaces;

// Hợp đồng cho upload, stream và dọn video; dữ liệu lớn đi qua object storage,
// còn service trả metadata/stream cho controller.
public interface ISocialMediaService
{
    /// <summary>Limit concurrent uploads, validate the spooled video, and store the file and metadata.</summary>
    Task<SocialMediaReceipt> Upload(Guid actor, Stream input, long length, CancellationToken cancellation);
    /// <summary>Authorize the video's post and open the requested byte range from object storage.</summary>
    Task<SocialVideo> Open(Guid viewer, long postId, string? range, CancellationToken cancellation);
    /// <summary>Remove expired spool files and unreferenced video objects eligible for cleanup.</summary>
    Task Cleanup(CancellationToken cancellation);
}

public interface ISocialObjectStorage
{
    /// <summary>Store the video stream as an MP4 under the supplied object key.</summary>
    Task WriteVideo(string key, Stream input, CancellationToken cancellation);
    /// <summary>Open the video object as a stream, applying byte offsets for a partial response.</summary>
    Task<(Stream Stream, bool IsPartial)> ReadVideo(string key, long start, long end, bool partial, CancellationToken cancellation);
    /// <summary>Delete the stored object identified by the supplied key.</summary>
    Task<bool> DeleteFileAsync(string key);
}
