using System;
using System.IO;
using System.Threading.Tasks;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;

namespace Services.Implementations;

public class StorageService : IStorageService, ISocialObjectStorage, IDisposable
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly string _serviceUrl;
    private readonly ILogger<StorageService> _logger;
    private readonly SemaphoreSlim _bucketCheck = new(1, 1);
    private volatile bool _bucketReady;

    /// <summary>Configures the object storage client used for replay files and social videos.</summary>
    public StorageService(IConfiguration configuration, ILogger<StorageService> logger)
    {
        _logger = logger;
        _serviceUrl = configuration["Storage:ServiceUrl"] ?? "http://localhost:9000";
        var accessKey = configuration["Storage:AccessKey"];
        var secretKey = configuration["Storage:SecretKey"];
        if (string.IsNullOrWhiteSpace(accessKey) || string.IsNullOrWhiteSpace(secretKey))
            throw new InvalidOperationException("Configure Storage:AccessKey and Storage:SecretKey.");
        _bucketName = configuration["Storage:BucketName"] ?? "pickleverse";

        var credentials = new BasicAWSCredentials(accessKey, secretKey);
        var config = new AmazonS3Config
        {
            ServiceURL = _serviceUrl,
            ForcePathStyle = true, // Use path-style addressing for local S3-compatible storage such as MinIO.
            UseHttp = _serviceUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        };

        _s3Client = new AmazonS3Client(credentials, config);
    }

    /// <summary>Check for the configured bucket and attempt to create it when absent.</summary>
    public async Task EnsureBucketExistsAsync()
    {
        if (_bucketReady) return;
        await _bucketCheck.WaitAsync();
        try
        {
            if (_bucketReady) return;
            var exists = await AmazonS3Util.DoesS3BucketExistV2Async(_s3Client, _bucketName);
            if (!exists)
            {
                _logger.LogInformation("Bucket '{BucketName}' chưa tồn tại. Đang tự động tạo bucket...", _bucketName);
                var putBucketRequest = new PutBucketRequest
                {
                    BucketName = _bucketName,
                    UseClientRegion = true
                };

                await _s3Client.PutBucketAsync(putBucketRequest);
                _logger.LogInformation("Tạo tự động Bucket '{BucketName}' thành công!", _bucketName);
            }
            else
            {
                _logger.LogInformation("Bucket '{BucketName}' đã tồn tại sẵn sàng sử dụng.", _bucketName);
            }
            _bucketReady = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi kiểm tra hoặc tự động tạo Bucket '{BucketName}'", _bucketName);
        }
        finally { _bucketCheck.Release(); }
    }

    /// <summary>Store the supplied file under a generated unique key and return the key.</summary>
    public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType)
    {
        var key = $"{Guid.NewGuid()}_{fileName}";
        await PutFileAsync(fileStream, key, contentType);
        return key;
    }

    /// <summary>Open an object as a stream using its storage key.</summary>
    public async Task<Stream?> GetFileAsync(string fileName)
    {
        try
        {
            var getRequest = new GetObjectRequest
            {
                BucketName = _bucketName,
                Key = fileName
            };

            using var response = await _s3Client.GetObjectAsync(getRequest);
            var memoryStream = new MemoryStream();
            await response.ResponseStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;
            return memoryStream;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }
    /// <summary>Write the supplied stream under the requested object key and content type.</summary>
    public async Task PutFileAsync(Stream fileStream, string objectKey, string contentType)
    {
        await EnsureBucketExistsAsync();
        long originalPosition = fileStream.CanSeek ? fileStream.Position : 0;
        // Send the object to S3 and leave the caller's input stream open.
        Task Put() => _s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = objectKey,
            InputStream = fileStream,
            ContentType = contentType,
            UseChunkEncoding = false,
            AutoCloseStream = false
        });
        try { await Put(); }
        catch (AmazonS3Exception error) when (error.ErrorCode == "NoSuchBucket")
        {
            _bucketReady = false;
            if (!fileStream.CanSeek) throw;
            fileStream.Position = originalPosition;
            await EnsureBucketExistsAsync();
            await Put();
        }
    }

    /// <summary>Delete the stored object identified by the supplied key.</summary>
    public async Task<bool> DeleteFileAsync(string fileName)
    {
        try
        {
            var deleteRequest = new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = fileName
            };

            await _s3Client.DeleteObjectAsync(deleteRequest);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa file '{FileName}' từ Bucket '{BucketName}'", fileName, _bucketName);
            return false;
        }
    }

    /// <summary>Build the object URL from the service endpoint, bucket, and file name.</summary>
    public string GetFileUrl(string fileName)
    {
        return $"{_serviceUrl.TrimEnd('/')}/{_bucketName}/{fileName}";
    }

    /// <summary>Store the video stream as an MP4 under the supplied object key.</summary>
    public async Task WriteVideo(string key, Stream input, CancellationToken cancellation)
    {
        await _s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucketName, Key = key, InputStream = input,
            ContentType = "video/mp4", UseChunkEncoding = false, AutoCloseStream = false
        }, cancellation);
    }

    /// <summary>Open the video object as a stream, applying byte offsets for a partial response.</summary>
    public async Task<(Stream Stream, bool IsPartial)> ReadVideo(string key, long start, long end, bool partial,
        CancellationToken cancellation)
    {
        var request = new GetObjectRequest { BucketName = _bucketName, Key = key };
        if (partial) request.ByteRange = new ByteRange(start, end);
        try
        {
            var response = await _s3Client.GetObjectAsync(request, cancellation);
            // Disposing the response stream also returns the underlying HTTP connection.
            return (response.ResponseStream, response.HttpStatusCode == System.Net.HttpStatusCode.PartialContent);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new Entities.Exceptions.NotFoundException("Video không còn sẵn sàng.");
        }
    }

    /// <summary>Release the S3 client and its underlying resources.</summary>
    public void Dispose() => _s3Client.Dispose();
}
