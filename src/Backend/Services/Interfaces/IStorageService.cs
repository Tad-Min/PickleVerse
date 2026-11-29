using System.IO;
using System.Threading.Tasks;

namespace Services.Interfaces;

public interface IStorageService
{
    /// <summary>Check for the configured bucket and attempt to create it when absent.</summary>
    Task EnsureBucketExistsAsync();
    /// <summary>Store the supplied file under a generated unique key and return the key.</summary>
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType);
    /// <summary>Write the supplied stream under the requested object key and content type.</summary>
    Task PutFileAsync(Stream fileStream, string objectKey, string contentType);
    /// <summary>Open an object as a stream using its storage key.</summary>
    Task<Stream?> GetFileAsync(string fileName);
    /// <summary>Delete the stored object identified by the supplied key.</summary>
    Task<bool> DeleteFileAsync(string fileName);
    /// <summary>Build the object URL from the service endpoint, bucket, and file name.</summary>
    string GetFileUrl(string fileName);
}
