
namespace Media.Api.Storage;

/// <summary>
/// Represents an upload that exceeds the configured size limit.
/// </summary>
public sealed class FileSizeLimitExceededException : IOException
{
    public long MaxFileSizeBytes { get; }

    public FileSizeLimitExceededException(
        long maxFileSizeBytes)
        : base("The uploaded file exceeds the maximum allowed size.")
    {
        MaxFileSizeBytes = maxFileSizeBytes;
    }
}
