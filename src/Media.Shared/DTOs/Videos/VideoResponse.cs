namespace Media.Shared.DTOs.Videos;

/// <summary>
/// Represents the basic information of an uploaded video.
/// </summary>
public sealed record VideoResponse
{
    /// <summary>
    /// Gets the unique identifier of the video.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the original uploaded file name.
    /// </summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the MIME content type of the video.
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// Gets the file size in bytes.
    /// </summary>
    public long FileSize { get; init; }

    /// <summary>
    /// Gets the creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}
