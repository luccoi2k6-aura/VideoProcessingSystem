namespace Media.Shared.Enums;

/// <summary>
/// Defines the supported video processing task types.
/// </summary>
public enum TaskType
{
    /// <summary>
    /// Generates a thumbnail image from a video.
    /// </summary>
    Thumbnail = 0,

    /// <summary>
    /// Extracts technical metadata from a video.
    /// </summary>
    Metadata = 1,

    /// <summary>
    /// Converts a video to a different quality or resolution.
    /// </summary>
    Transcode = 2
}
