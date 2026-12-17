namespace Media.Shared.Entities;

/// <summary>
/// Represents an uploaded video in the system.
/// </summary>
public class Video
{
    /// <summary>
    /// Gets or sets the unique identifier of the video.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the original uploaded file name.
    /// </summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the relative path of the stored video.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the MIME content type of the video.
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the file size in bytes.
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Gets or sets the creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the processing jobs associated with this video.
    /// </summary>
    public ICollection<Job> Jobs { get; set; } = new List<Job>();
}
