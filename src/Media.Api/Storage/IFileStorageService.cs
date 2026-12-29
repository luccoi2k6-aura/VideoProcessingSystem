
namespace Media.Api.Storage;

/// <summary>
/// Defines operations for storing and accessing media files.
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Saves an uploaded video using a unique file name.
    /// </summary>
    /// <param name="content">The uploaded video stream.</param>
    /// <param name="originalFileName">The original file name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The relative path of the successfully stored file.
    /// </returns>
    /// <remarks>
    /// Reads from the current stream position.
    /// Does not dispose the supplied stream.
    /// </remarks>
    Task<string> SaveUploadAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a stored media file for reading.
    /// </summary>
    /// <param name="relativePath">The relative file path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A readable file stream.</returns>
    /// <remarks>
    /// The caller is responsible for disposing the returned stream.
    /// </remarks>
    Task<Stream> OpenReadAsync(
        string relativePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a stored media file if it exists.
    /// </summary>
    /// <param name="relativePath">The relative file path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteAsync(
        string relativePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether a stored media file exists.
    /// </summary>
    /// <param name="relativePath">The relative file path.</param>
    /// <returns>
    /// True if the file exists; otherwise, false.
    /// </returns>
    bool Exists(string relativePath);
}
