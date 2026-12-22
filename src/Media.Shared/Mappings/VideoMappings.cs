using Media.Shared.DTOs.Videos;
using Media.Shared.Entities;

namespace Media.Shared.Mappings;

/// <summary>
/// Provides mapping methods for uploaded videos.
/// </summary>
public static class VideoMappings
{
    /// <summary>
    /// Converts a Video entity to a VideoResponse DTO.
    /// </summary>
    public static VideoResponse ToResponse(this Video video)
    {
        ArgumentNullException.ThrowIfNull(video);

        return new VideoResponse
        {
            Id = video.Id,
            OriginalFileName = video.OriginalFileName,
            ContentType = video.ContentType,
            FileSize = video.FileSize,
            CreatedAt = video.CreatedAt
        };
    }

    /// <summary>
    /// Converts a Video entity to a VideoDetailResponse DTO.
    /// </summary>
    public static VideoDetailResponse ToDetailResponse(
        this Video video)
    {
        ArgumentNullException.ThrowIfNull(video);

        return new VideoDetailResponse
        {
            Id = video.Id,
            OriginalFileName = video.OriginalFileName,
            ContentType = video.ContentType,
            FileSize = video.FileSize,
            CreatedAt = video.CreatedAt,

            Jobs = video.Jobs
                .OrderByDescending(job => job.CreatedAt)
                .ThenBy(job => job.Id)
                .Select(job => job.ToResponse())
                .ToArray()
        };
    }
}
