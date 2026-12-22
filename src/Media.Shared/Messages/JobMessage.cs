namespace Media.Shared.Messages;

/// <summary>
/// Represents a message requesting the processing of a video job.
/// </summary>
public sealed record JobMessage
{
    /// <summary>
    /// Gets the unique identifier of the job to be processed.
    /// </summary>
    public Guid JobId { get; init; }
}
