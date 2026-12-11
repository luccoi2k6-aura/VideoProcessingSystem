namespace Media.Shared.Enums;

/// <summary>
/// Defines the processing status of a video job.
/// </summary>
public enum JobStatus
{
    /// <summary>
    /// The job has been created and is waiting to be published.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// The job has been published to the message queue.
    /// </summary>
    Queued = 1,

    /// <summary>
    /// The job is currently being processed by a worker.
    /// </summary>
    Processing = 2,

    /// <summary>
    /// The job has completed successfully.
    /// </summary>
    Completed = 3,

    /// <summary>
    /// The job has failed.
    /// </summary>
    Failed = 4
}
