
using Media.Api.Options;
using Media.Api.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace Media.Api.StorageTests;

internal sealed class StorageTestContext : IDisposable
{
    public string RootPath { get; }

    public StorageOptions StorageOptions { get; }

    public UploadOptions UploadOptions { get; }

    public IFileStorageService Storage { get; }

    public StorageTestContext(
        long maxFileSizeBytes = 1024)
    {
        RootPath = Path.Combine(
            Path.GetTempPath(),
            $"media-storage-tests-{Guid.NewGuid():N}");

        StorageOptions = new StorageOptions
        {
            RootPath = RootPath,
            UploadsDirectory = "uploads",
            ThumbnailsDirectory = "thumbnails",
            MetadataDirectory = "metadata",
            OutputsDirectory = "outputs"
        };

        UploadOptions = new UploadOptions
        {
            MaxFileSizeBytes = maxFileSizeBytes
        };

        try
        {
            Storage = CreateService(
                StorageOptions,
                UploadOptions);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static IFileStorageService CreateService(
        StorageOptions storageOptions,
        UploadOptions uploadOptions)
    {
        return new LocalFileStorageService(
            global::Microsoft.Extensions.Options.Options
                .Create(storageOptions),

            global::Microsoft.Extensions.Options.Options
                .Create(uploadOptions),

            NullLogger<LocalFileStorageService>.Instance);
    }

    public string GetFullPath(string relativePath)
    {
        return Path.Combine(
            RootPath,
            relativePath.Replace(
                '/',
                Path.DirectorySeparatorChar));
    }

    public string[] GetUploadFiles()
    {
        return Directory.GetFiles(
            Path.Combine(RootPath, "uploads"),
            "*",
            SearchOption.TopDirectoryOnly);
    }

    public async Task<string> SaveAsync(
        byte[] content,
        string fileName = "video.mp4",
        CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(content);

        return await Storage.SaveUploadAsync(
            stream,
            fileName,
            cancellationToken);
    }

    public async Task<byte[]> ReadAsync(
        string relativePath)
    {
        await using var stream =
            await Storage.OpenReadAsync(relativePath);

        using var destination = new MemoryStream();

        await stream.CopyToAsync(destination);

        return destination.ToArray();
    }

    public void Dispose()
    {
        if (Directory.Exists(RootPath))
        {
            Directory.Delete(
                RootPath,
                recursive: true);
        }
    }
}
