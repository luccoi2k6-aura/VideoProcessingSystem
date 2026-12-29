
namespace Media.Api.Options;

/// <summary>
/// Defines configuration settings for video uploads.
/// </summary>
public sealed class UploadOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Upload";

    /// <summary>
    /// Maximum allowed video file size in bytes.
    /// Default: 100 MiB.
    /// </summary>
    public long MaxFileSizeBytes { get; set; }
        = 100L * 1024 * 1024;

    /// <summary>
    /// Allowed video file extensions.
    /// </summary>
    public string[] AllowedExtensions { get; set; } =
    [
        ".mp4",
        ".mov",
        ".avi",
        ".mkv",
        ".webm"
    ];

    /// <summary>
    /// Allowed video MIME content types.
    /// </summary>
    public string[] AllowedContentTypes { get; set; } =
    [
        "video/mp4",
        "video/quicktime",
        "video/x-msvideo",
        "video/avi",
        "video/x-matroska",
        "video/webm"
    ];
}
