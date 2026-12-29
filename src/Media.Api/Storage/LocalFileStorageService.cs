
using Media.Api.Options;
using Microsoft.Extensions.Options;

namespace Media.Api.Storage;

/// <summary>
/// Provides secure local file system storage for media files.
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    private const int BufferSize = 81920;

    private const string TemporaryFileSuffix = ".uploading";

    private readonly string _rootPath;
    private readonly string _uploadsDirectory;
    private readonly HashSet<string> _allowedDirectories;
    private readonly HashSet<string> _allowedExtensions;
    private readonly long _maxFileSizeBytes;
    private readonly ILogger<LocalFileStorageService> _logger;

    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

    /// <summary>
    /// Initializes the local file storage service.
    /// </summary>
    public LocalFileStorageService(
        IOptions<StorageOptions> storageOptions,
        IOptions<UploadOptions> uploadOptions,
        ILogger<LocalFileStorageService> logger)
    {
        ArgumentNullException.ThrowIfNull(storageOptions);
        ArgumentNullException.ThrowIfNull(uploadOptions);
        ArgumentNullException.ThrowIfNull(logger);

        var storage = storageOptions.Value;
        var upload = uploadOptions.Value;

        _logger = logger;

        if (string.IsNullOrWhiteSpace(storage.RootPath))
        {
            throw new InvalidOperationException(
                "Storage root path must not be empty.");
        }

        if (upload.MaxFileSizeBytes <= 0)
        {
            throw new InvalidOperationException(
                "Maximum upload size must be greater than zero.");
        }

        _rootPath = Path.GetFullPath(storage.RootPath);

        _maxFileSizeBytes = upload.MaxFileSizeBytes;

        _uploadsDirectory = ValidateDirectoryName(
            storage.UploadsDirectory);

        _allowedDirectories = new HashSet<string>(
            PathComparer)
        {
            _uploadsDirectory,
            ValidateDirectoryName(storage.ThumbnailsDirectory),
            ValidateDirectoryName(storage.MetadataDirectory),
            ValidateDirectoryName(storage.OutputsDirectory)
        };

        if (_allowedDirectories.Count != 4)
        {
            throw new InvalidOperationException(
                "Storage directories must be distinct.");
        }

        if (upload.AllowedExtensions is null ||
            upload.AllowedExtensions.Length == 0)
        {
            throw new InvalidOperationException(
                "At least one upload extension is required.");
        }

        if (upload.AllowedExtensions.Any(extension =>
            string.IsNullOrWhiteSpace(extension) ||
            extension.Length < 2 ||
            extension.Length > 16 ||
            !extension.StartsWith('.') ||
            extension.Skip(1).Any(character =>
                !char.IsAsciiLetterOrDigit(character)) ||
            extension.Equals(
                TemporaryFileSuffix,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "An allowed upload extension is invalid.");
        }

        _allowedExtensions = new HashSet<string>(
            upload.AllowedExtensions,
            StringComparer.OrdinalIgnoreCase);

        InitializeDirectories();
    }

    /// <inheritdoc />
    public async Task<string> SaveUploadAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            originalFileName);

        cancellationToken.ThrowIfCancellationRequested();

        if (!content.CanRead)
        {
            throw new ArgumentException(
                "The supplied stream must be readable.",
                nameof(content));
        }

        var extension = Path.GetExtension(originalFileName)
            .ToLowerInvariant();

        if (!_allowedExtensions.Contains(extension))
        {
            throw new ArgumentException(
                "The file extension is not allowed.",
                nameof(originalFileName));
        }

        var storedFileName =
            $"{Guid.NewGuid():D}{extension}";

        var relativePath =
            $"{_uploadsDirectory}/{storedFileName}";

        var fullPath = ResolvePath(relativePath);

        var temporaryPath = ResolvePath(
            $"{relativePath}{TemporaryFileSuffix}",
            allowTemporaryFile: true);

        var temporaryFileCreated = false;

        try
        {
            long totalBytes = 0;

            await using (var destination = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous |
                FileOptions.SequentialScan))
            {
                temporaryFileCreated = true;

                var buffer = new byte[BufferSize];

                while (true)
                {
                    var bytesRead = await content.ReadAsync(
                        buffer.AsMemory(),
                        cancellationToken);

                    if (bytesRead == 0)
                    {
                        break;
                    }

                    if (bytesRead >
                        _maxFileSizeBytes - totalBytes)
                    {
                        throw new FileSizeLimitExceededException(
                            _maxFileSizeBytes);
                    }

                    await destination.WriteAsync(
                        buffer.AsMemory(0, bytesRead),
                        cancellationToken);

                    totalBytes += bytesRead;
                }

                if (totalBytes == 0)
                {
                    throw new EmptyUploadException();
                }

                await destination.FlushAsync(
                    cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();

            StoragePathSecurity.EnsureNoReparsePoints(
                temporaryPath);

            StoragePathSecurity.EnsureNoReparsePoints(
                fullPath);

            File.Move(
                temporaryPath,
                fullPath,
                overwrite: false);

            temporaryFileCreated = false;

            _logger.LogInformation(
                "Media file saved. Path: {RelativePath}, Size: {FileSize}",
                relativePath,
                totalBytes);

            return relativePath;
        }
        catch (Exception exception)
        {
            if (temporaryFileCreated)
            {
                TryDeleteTemporaryFile(temporaryPath);
            }

            if (exception is OperationCanceledException)
            {
                _logger.LogInformation(
                    "Media upload was cancelled.");
            }
            else if (
                exception is FileSizeLimitExceededException ||
                exception is EmptyUploadException)
            {
                _logger.LogWarning(
                    "Media upload rejected. Reason: {Reason}",
                    exception.Message);
            }
            else
            {
                _logger.LogError(
                    exception,
                    "Failed to save media file.");
            }

            throw;
        }
    }

    /// <inheritdoc />
    public Task<Stream> OpenReadAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = ResolvePath(relativePath);

        try
        {
            Stream stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                FileOptions.Asynchronous |
                FileOptions.SequentialScan);

            return Task.FromResult(stream);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw new FileNotFoundException(
                "The stored media file was not found.",
                exception);
        }
    }

    /// <inheritdoc />
    public Task DeleteAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = ResolvePath(relativePath);

        try
        {
            File.Delete(fullPath);
        }
        catch (DirectoryNotFoundException)
        {
            // A missing directory also means the file is absent.
        }

        _logger.LogDebug(
            "Media file deletion completed. Path: {RelativePath}",
            relativePath);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public bool Exists(string relativePath)
    {
        var fullPath = ResolvePath(relativePath);

        return File.Exists(fullPath);
    }

    /// <summary>
    /// Creates and validates the configured storage directories.
    /// </summary>
    private void InitializeDirectories()
    {
        StoragePathSecurity.EnsureNoReparsePoints(
            _rootPath);

        Directory.CreateDirectory(_rootPath);

        StoragePathSecurity.EnsureNoReparsePoints(
            _rootPath);

        foreach (var directory in _allowedDirectories)
        {
            var directoryPath = Path.Combine(
                _rootPath,
                directory);

            StoragePathSecurity.EnsureNoReparsePoints(
                directoryPath);

            Directory.CreateDirectory(directoryPath);

            StoragePathSecurity.EnsureNoReparsePoints(
                directoryPath);
        }

        _logger.LogInformation(
            "Media storage directories initialized.");
    }

    /// <summary>
    /// Resolves and validates a relative media path.
    /// </summary>
    private string ResolvePath(
        string relativePath,
        bool allowTemporaryFile = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            relativePath);

        if (Path.IsPathRooted(relativePath) ||
            relativePath.Contains('\\') ||
            relativePath.Contains(':'))
        {
            throw new ArgumentException(
                "Only relative media paths are allowed.",
                nameof(relativePath));
        }

        var segments = relativePath.Split('/');

        if (segments.Length < 2 ||
            segments.Any(segment =>
                !StoragePathSecurity.IsSafeSegment(segment)) ||
            !_allowedDirectories.Contains(segments[0]))
        {
            throw new ArgumentException(
                "The media path is invalid.",
                nameof(relativePath));
        }

        for (var index = 0; index < segments.Length; index++)
        {
            if (segments[index].EndsWith(
                TemporaryFileSuffix,
                StringComparison.OrdinalIgnoreCase))
            {
                var isInternalTemporaryFile =
                    allowTemporaryFile &&
                    index == segments.Length - 1;

                if (!isInternalTemporaryFile)
                {
                    throw new ArgumentException(
                        "Temporary media files cannot be accessed.",
                        nameof(relativePath));
                }
            }
        }

        var normalizedPath = relativePath.Replace(
            '/',
            Path.DirectorySeparatorChar);

        var fullPath = Path.GetFullPath(
            Path.Combine(_rootPath, normalizedPath));

        var rootPrefix =
            Path.EndsInDirectorySeparator(_rootPath)
                ? _rootPath
                : _rootPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(
            rootPrefix,
            PathComparison))
        {
            throw new ArgumentException(
                "The media path is outside the storage root.",
                nameof(relativePath));
        }

        StoragePathSecurity.EnsureNoReparsePoints(
            fullPath);

        return fullPath;
    }

    /// <summary>
    /// Validates a single storage directory name.
    /// </summary>
    private static string ValidateDirectoryName(
        string directoryName)
    {
        if (!StoragePathSecurity.IsSafeSegment(directoryName) ||
            directoryName.EndsWith(
                TemporaryFileSuffix,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "A storage directory name is invalid.");
        }

        return directoryName;
    }

    /// <summary>
    /// Attempts to remove an incomplete upload safely.
    /// </summary>
    private void TryDeleteTemporaryFile(
        string temporaryPath)
    {
        try
        {
            StoragePathSecurity.EnsureNoReparsePoints(
                temporaryPath);

            File.Delete(temporaryPath);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to remove an incomplete upload.");
        }
    }
}
