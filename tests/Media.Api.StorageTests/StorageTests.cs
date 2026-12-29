
using System.Diagnostics;
using Media.Api.Options;
using Media.Api.Storage;

namespace Media.Api.StorageTests;

internal static class StorageTests
{
    public static async Task RunAllAsync(TestRunner runner)
    {
        // ==========================================
        // GROUP 1: CONFIGURATION (5 TESTS)
        // ==========================================

        runner.BeginGroup("GROUP 1 - CONFIGURATION");

        await runner.RunAsync(
            "01. Default upload configuration",
            () =>
            {
                var options = new UploadOptions();

                TestAssert.Equal(
                    104857600L,
                    options.MaxFileSizeBytes);

                TestAssert.Equal(
                    5,
                    options.AllowedExtensions.Length);

                TestAssert.Equal(
                    6,
                    options.AllowedContentTypes.Length);
            });

        await runner.RunAsync(
            "02. Storage directories are initialized",
            () =>
            {
                using var context = new StorageTestContext();

                foreach (var directory in new[]
                {
                    "uploads",
                    "thumbnails",
                    "metadata",
                    "outputs"
                })
                {
                    TestAssert.True(
                        Directory.Exists(
                            context.GetFullPath(directory)));
                }
            });

        await runner.RunAsync(
            "03. Reject empty root path",
            () =>
            {
                TestAssert.Throws<InvalidOperationException>(
                    () => StorageTestContext.CreateService(
                        new StorageOptions { RootPath = "" },
                        new UploadOptions()));
            });

        await runner.RunAsync(
            "04. Reject invalid maximum file size",
            () =>
            {
                using var context = new StorageTestContext();

                context.UploadOptions.MaxFileSizeBytes = 0;

                TestAssert.Throws<InvalidOperationException>(
                    () => StorageTestContext.CreateService(
                        context.StorageOptions,
                        context.UploadOptions));
            });

        await runner.RunAsync(
            "05. Reject duplicate storage directories",
            () =>
            {
                using var context = new StorageTestContext();

                context.StorageOptions.OutputsDirectory =
                    "uploads";

                TestAssert.Throws<InvalidOperationException>(
                    () => StorageTestContext.CreateService(
                        context.StorageOptions,
                        context.UploadOptions));
            });

        // ==========================================
        // GROUP 2: UPLOAD (10 TESTS)
        // ==========================================

        runner.BeginGroup("GROUP 2 - UPLOAD");

        await runner.RunAsync(
            "06. Save MP4 file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3, 4]);

                TestAssert.True(
                    File.Exists(context.GetFullPath(path)));
            });

        await runner.RunAsync(
            "07. Save MOV file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "video.mov");

                TestAssert.True(path.EndsWith(".mov"));
            });

        await runner.RunAsync(
            "08. Save AVI file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "video.avi");

                TestAssert.True(path.EndsWith(".avi"));
            });

        await runner.RunAsync(
            "09. Save MKV file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "video.mkv");

                TestAssert.True(path.EndsWith(".mkv"));
            });

        await runner.RunAsync(
            "10. Save WEBM file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "video.webm");

                TestAssert.True(path.EndsWith(".webm"));
            });

        await runner.RunAsync(
            "11. Normalize uppercase extension",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "VIDEO.MP4");

                TestAssert.True(path.EndsWith(".mp4"));
            });

        await runner.RunAsync(
            "12. Generate GUID file name",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync(
                    [1, 2, 3],
                    "original.mp4");

                var fileName =
                    Path.GetFileNameWithoutExtension(path);

                TestAssert.True(
                    Guid.TryParse(fileName, out _));
            });

        await runner.RunAsync(
            "13. Return relative storage path",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync([1]);

                TestAssert.False(Path.IsPathRooted(path));

                TestAssert.True(
                    path.StartsWith("uploads/"));

                TestAssert.False(path.Contains('\\'));
            });

        await runner.RunAsync(
            "14. Preserve file content",
            async () =>
            {
                using var context = new StorageTestContext();

                byte[] expected =
                    [0, 1, 2, 127, 128, 255];

                var path =
                    await context.SaveAsync(expected);

                var actual =
                    await context.ReadAsync(path);

                TestAssert.SequenceEqual(
                    expected,
                    actual);
            });

        await runner.RunAsync(
            "15. Save file at exact size limit",
            async () =>
            {
                using var context =
                    new StorageTestContext(1024);

                var content = new byte[1024];

                var path =
                    await context.SaveAsync(content);

                var fileInfo = new FileInfo(
                    context.GetFullPath(path));

                TestAssert.Equal(1024L, fileInfo.Length);
            });

        // ==========================================
        // GROUP 3: READ, EXISTS, DELETE (5 TESTS)
        // ==========================================

        runner.BeginGroup("GROUP 3 - READ, EXISTS, DELETE");

        await runner.RunAsync(
            "16. Open existing file for reading",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync([1, 2]);

                await using var stream =
                    await context.Storage.OpenReadAsync(path);

                TestAssert.True(stream.CanRead);
                TestAssert.False(stream.CanWrite);
            });

        await runner.RunAsync(
            "17. Exists returns true for existing file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync([1]);

                TestAssert.True(
                    context.Storage.Exists(path));
            });

        await runner.RunAsync(
            "18. Exists returns false for missing file",
            () =>
            {
                using var context = new StorageTestContext();

                TestAssert.False(
                    context.Storage.Exists(
                        "uploads/missing.mp4"));
            });

        await runner.RunAsync(
            "19. Delete existing file",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync([1]);

                await context.Storage.DeleteAsync(path);

                TestAssert.False(
                    context.Storage.Exists(path));
            });

        await runner.RunAsync(
            "20. Delete is idempotent",
            async () =>
            {
                using var context = new StorageTestContext();

                var path = await context.SaveAsync([1]);

                await context.Storage.DeleteAsync(path);
                await context.Storage.DeleteAsync(path);

                TestAssert.False(
                    context.Storage.Exists(path));
            });

        // ==========================================
        // GROUP 4: VALIDATION AND RECOVERY (8 TESTS)
        // ==========================================

        runner.BeginGroup(
            "GROUP 4 - VALIDATION AND RECOVERY");

        await runner.RunAsync(
            "21. Reject empty upload",
            async () =>
            {
                using var context = new StorageTestContext();

                await TestAssert.ThrowsAsync<
                    EmptyUploadException>(
                    () => context.SaveAsync([]));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        await runner.RunAsync(
            "22. Reject file exceeding size limit",
            async () =>
            {
                using var context =
                    new StorageTestContext(1024);

                await TestAssert.ThrowsAsync<
                    FileSizeLimitExceededException>(
                    () => context.SaveAsync(
                        new byte[1025]));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        await runner.RunAsync(
            "23. Reject unsupported extension",
            async () =>
            {
                using var context = new StorageTestContext();

                await TestAssert.ThrowsAsync<
                    ArgumentException>(
                    () => context.SaveAsync(
                        [1, 2, 3],
                        "program.exe"));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        await runner.RunAsync(
            "24. Reject file without extension",
            async () =>
            {
                using var context = new StorageTestContext();

                await TestAssert.ThrowsAsync<
                    ArgumentException>(
                    () => context.SaveAsync(
                        [1, 2, 3],
                        "video"));
            });

        await runner.RunAsync(
            "25. Reject missing file on read",
            async () =>
            {
                using var context = new StorageTestContext();

                await TestAssert.ThrowsAsync<
                    FileNotFoundException>(
                    async () =>
                    {
                        await using var stream =
                            await context.Storage.OpenReadAsync(
                                "uploads/missing.mp4");
                    });
            });

        await runner.RunAsync(
            "26. Reject pre-cancelled upload",
            async () =>
            {
                using var context = new StorageTestContext();

                using var cancellation =
                    new CancellationTokenSource();

                cancellation.Cancel();

                await TestAssert.ThrowsAsync<
                    OperationCanceledException>(
                    () => context.SaveAsync(
                        [1, 2, 3],
                        cancellationToken:
                            cancellation.Token));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        await runner.RunAsync(
            "27. Cleanup after cancellation during upload",
            async () =>
            {
                using var context = new StorageTestContext();

                using var cancellation =
                    new CancellationTokenSource();

                using var stream = new InterruptedStream(
                    cancellation);

                await TestAssert.ThrowsAsync<
                    OperationCanceledException>(
                    () => context.Storage.SaveUploadAsync(
                        stream,
                        "video.mp4",
                        cancellation.Token));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        await runner.RunAsync(
            "28. Cleanup after stream read failure",
            async () =>
            {
                using var context = new StorageTestContext();

                using var stream = new InterruptedStream();

                await TestAssert.ThrowsAsync<IOException>(
                    () => context.Storage.SaveUploadAsync(
                        stream,
                        "video.mp4"));

                TestAssert.Equal(
                    0,
                    context.GetUploadFiles().Length);
            });

        // ==========================================
        // GROUP 5: PATH SECURITY (16 TESTS)
        // ==========================================

        runner.BeginGroup("GROUP 5 - PATH SECURITY");

        string[] invalidPaths =
        [
            "../secret.txt",
            "uploads/../secret.txt",
            "uploads/../../secret.txt",
            "/uploads/video.mp4",
            "C:/Windows/video.mp4",
            @"uploads\video.mp4",
            "unknown/video.mp4",
            "uploads//video.mp4",
            "uploads/./video.mp4",
            "uploads/CON.mp4",
            "uploads/NUL.txt",
            "uploads/COM1.mp4",
            "uploads/video.mp4:stream",
            "uploads/video.mp4.",
            "uploads/video.mp4 ",
            "uploads/video.mp4.uploading"
        ];

        for (var index = 0;
             index < invalidPaths.Length;
             index++)
        {
            var path = invalidPaths[index];

            var testNumber = 29 + index;

            await runner.RunAsync(
                $"{testNumber:D2}. Reject path: {path}",
                async () =>
                {
                    using var context =
                        new StorageTestContext();

                    TestAssert.Throws<ArgumentException>(
                        () => context.Storage.Exists(path));

                    await TestAssert.ThrowsAsync<
                        ArgumentException>(
                        () => context.Storage.DeleteAsync(path));

                    await TestAssert.ThrowsAsync<
                        ArgumentException>(
                        async () =>
                        {
                            await using var stream =
                                await context.Storage
                                    .OpenReadAsync(path);
                        });
                });
        }

        // ==========================================
        // GROUP 6: SYMBOLIC LINKS (4 TESTS)
        // ==========================================

        runner.BeginGroup(
            "GROUP 6 - SYMBOLIC LINKS AND JUNCTIONS");

        await runner.RunAsync(
            "45. Reject symbolic link on read",
            async () =>
            {
                using var context = new StorageTestContext();

                var target = context.GetFullPath(
                    "target.mp4");

                File.WriteAllBytes(target, [1, 2, 3]);

                var link = context.GetFullPath(
                    "uploads/link.mp4");

                CreateFileLinkOrSkip(link, target);

                try
                {
                    await TestAssert.ThrowsAsync<
                        UnauthorizedAccessException>(
                        async () =>
                        {
                            await using var stream =
                                await context.Storage
                                    .OpenReadAsync(
                                        "uploads/link.mp4");
                        });
                }
                finally
                {
                    File.Delete(link);
                }
            });

        await runner.RunAsync(
            "46. Reject symbolic link on delete",
            async () =>
            {
                using var context = new StorageTestContext();

                var target = context.GetFullPath(
                    "target.mp4");

                File.WriteAllBytes(target, [1, 2, 3]);

                var link = context.GetFullPath(
                    "uploads/link.mp4");

                CreateFileLinkOrSkip(link, target);

                try
                {
                    await TestAssert.ThrowsAsync<
                        UnauthorizedAccessException>(
                        () => context.Storage.DeleteAsync(
                            "uploads/link.mp4"));

                    TestAssert.True(File.Exists(target));

                    TestAssert.SequenceEqual(
                        new byte[] { 1, 2, 3 },
                        File.ReadAllBytes(target));
                }
                finally
                {
                    File.Delete(link);
                }
            });

        await runner.RunAsync(
            "47. Reject directory symbolic link",
            () =>
            {
                using var context = new StorageTestContext();

                var target = context.GetFullPath(
                    "target-directory");

                Directory.CreateDirectory(target);

                File.WriteAllBytes(
                    Path.Combine(target, "video.mp4"),
                    [1, 2, 3]);

                var link = context.GetFullPath(
                    "uploads/linked-directory");

                CreateDirectoryLinkOrSkip(link, target);

                try
                {
                    TestAssert.Throws<
                        UnauthorizedAccessException>(
                        () => context.Storage.Exists(
                            "uploads/linked-directory/video.mp4"));
                }
                finally
                {
                    Directory.Delete(link);
                }
            });

        await runner.RunAsync(
            "48. Reject Windows junction",
            async () =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    throw new TestSkippedException(
                        "Windows junctions require Windows.");
                }

                using var context = new StorageTestContext();

                var target = context.GetFullPath(
                    "target-directory");

                Directory.CreateDirectory(target);

                File.WriteAllBytes(
                    Path.Combine(target, "video.mp4"),
                    [1, 2, 3]);

                var junction = context.GetFullPath(
                    "uploads/junction");

                await CreateJunctionOrSkipAsync(
                    junction,
                    target);

                try
                {
                    TestAssert.Throws<
                        UnauthorizedAccessException>(
                        () => context.Storage.Exists(
                            "uploads/junction/video.mp4"));
                }
                finally
                {
                    Directory.Delete(junction);
                }
            });

        // ==========================================
        // GROUP 7: CONCURRENCY (2 TESTS)
        // ==========================================

        runner.BeginGroup("GROUP 7 - CONCURRENCY");

        await runner.RunAsync(
            "49. Concurrent uploads generate unique paths",
            async () =>
            {
                using var context = new StorageTestContext();

                var tasks = Enumerable.Range(0, 10)
                    .Select(_ => context.SaveAsync(
                        [1, 2, 3],
                        "same-name.mp4"))
                    .ToArray();

                var paths = await Task.WhenAll(tasks);

                TestAssert.Equal(
                    10,
                    paths.Distinct().Count());

                TestAssert.Equal(
                    10,
                    context.GetUploadFiles().Length);

                TestAssert.True(
                    paths.All(context.Storage.Exists));
            });

        await runner.RunAsync(
            "50. Concurrent uploads preserve content",
            async () =>
            {
                using var context = new StorageTestContext();

                var tasks = Enumerable.Range(1, 10)
                    .Select(async index =>
                    {
                        var expected = Enumerable.Repeat(
                            (byte)index,
                            512).ToArray();

                        var path = await context.SaveAsync(
                            expected,
                            "same-name.mp4");

                        var actual =
                            await context.ReadAsync(path);

                        TestAssert.SequenceEqual(
                            expected,
                            actual);
                    })
                    .ToArray();

                await Task.WhenAll(tasks);

                TestAssert.Equal(
                    10,
                    context.GetUploadFiles().Length);

                TestAssert.False(
                    context.GetUploadFiles().Any(
                        file => file.EndsWith(
                            ".uploading",
                            StringComparison.OrdinalIgnoreCase)));
            });
    }

    // ==============================================
    // SYMBOLIC LINK HELPERS
    // ==============================================

    private static void CreateFileLinkOrSkip(
        string link,
        string target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
        }
        catch (Exception exception)
            when (exception is UnauthorizedAccessException
                or IOException
                or PlatformNotSupportedException)
        {
            throw new TestSkippedException(
                $"Cannot create file symbolic link: " +
                exception.Message);
        }
    }

    private static void CreateDirectoryLinkOrSkip(
        string link,
        string target)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
        }
        catch (Exception exception)
            when (exception is UnauthorizedAccessException
                or IOException
                or PlatformNotSupportedException)
        {
            throw new TestSkippedException(
                $"Cannot create directory symbolic link: " +
                exception.Message);
        }
    }

    private static async Task CreateJunctionOrSkipAsync(
        string junction,
        string target)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments =
                $"/d /c mklink /J \"{junction}\" \"{target}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new TestSkippedException(
                "Cannot start junction creation process.");

        var outputTask =
            process.StandardOutput.ReadToEndAsync();

        var errorTask =
            process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new TestSkippedException(
                $"Cannot create junction: {output} {error}");
        }
    }

    // ==============================================
    // INTERRUPTED STREAM
    // ==============================================

    private sealed class InterruptedStream : MemoryStream
    {
        private readonly CancellationTokenSource?
            _cancellation;

        private int _readCount;

        public InterruptedStream(
            CancellationTokenSource? cancellation = null)
            : base(new byte[256])
        {
            _cancellation = cancellation;
        }

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _readCount++;

            if (_readCount == 1)
            {
                return base.ReadAsync(
                    buffer[..Math.Min(buffer.Length, 128)],
                    cancellationToken);
            }

            if (_cancellation is not null)
            {
                _cancellation.Cancel();

                cancellationToken
                    .ThrowIfCancellationRequested();
            }

            throw new IOException(
                "Simulated stream read failure.");
        }
    }
}
