
namespace Media.Api.Options;

/// <summary>
/// Defines configuration settings for media file storage.
/// </summary>
public sealed class StorageOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Storage";

    /// <summary>
    /// Root directory for all media files.
    /// </summary>
    public string RootPath { get; set; } = "data";

    /// <summary>
    /// Directory for original uploaded videos.
    /// </summary>
    public string UploadsDirectory { get; set; } = "uploads";

    /// <summary>
    /// Directory for generated video thumbnails.
    /// </summary>
    public string ThumbnailsDirectory { get; set; } = "thumbnails";

    /// <summary>
    /// Directory for extracted video metadata.
    /// </summary>
    public string MetadataDirectory { get; set; } = "metadata";

    /// <summary>
    /// Directory for processed video outputs.
    /// </summary>
    public string OutputsDirectory { get; set; } = "outputs";
}
