
namespace Media.Api.Storage;

/// <summary>
/// Provides security checks for media storage paths.
/// </summary>
internal static class StoragePathSecurity
{
    private static readonly char[] ForbiddenCharacters =
    [
        '<', '>', ':', '"', '/',
        '\\', '|', '?', '*'
    ];

    private static readonly HashSet<string> ReservedNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CON",
            "PRN",
            "AUX",
            "NUL",
            "CONIN$",
            "CONOUT$",
            "COM1", "COM2", "COM3",
            "COM4", "COM5", "COM6",
            "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3",
            "LPT4", "LPT5", "LPT6",
            "LPT7", "LPT8", "LPT9",
            "COM\u00B9", "COM\u00B2", "COM\u00B3",
            "LPT\u00B9", "LPT\u00B2", "LPT\u00B3"
        };

    /// <summary>
    /// Determines whether a path segment is safe
    /// and compatible with Windows and Linux.
    /// </summary>
    public static bool IsSafeSegment(string? segment)
    {
        if (string.IsNullOrWhiteSpace(segment) ||
            segment == "." ||
            segment == ".." ||
            segment.EndsWith('.') ||
            segment.EndsWith(' ') ||
            segment.Length > 255)
        {
            return false;
        }

        if (segment.IndexOfAny(ForbiddenCharacters) >= 0 ||
            segment.IndexOfAny(
                Path.GetInvalidFileNameChars()) >= 0 ||
            segment.Any(char.IsControl))
        {
            return false;
        }

        var baseName = segment.Split('.')[0].TrimEnd(' ');

        return !ReservedNames.Contains(baseName);
    }

    /// <summary>
    /// Rejects symbolic links and other reparse points.
    /// </summary>
    public static void EnsureNotReparsePoint(string path)
    {
        FileAttributes attributes;

        try
        {
            attributes = File.GetAttributes(path);
        }
        catch (FileNotFoundException)
        {
            return;
        }
        catch (DirectoryNotFoundException)
        {
            return;
        }

        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new UnauthorizedAccessException(
                "Symbolic links and reparse points are not allowed in media storage.");
        }
    }

    /// <summary>
    /// Checks every existing component of an absolute path.
    /// </summary>
    public static void EnsureNoReparsePoints(string fullPath)
    {
        var normalizedPath = Path.GetFullPath(fullPath);

        var pathRoot = Path.GetPathRoot(normalizedPath)
            ?? throw new InvalidOperationException(
                "The storage path has no valid root.");

        var currentPath = pathRoot;

        EnsureNotReparsePoint(currentPath);

        var remainingPath = normalizedPath[pathRoot.Length..];

        var segments = remainingPath.Split(
            Path.DirectorySeparatorChar,
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var segment in segments)
        {
            currentPath = Path.Combine(currentPath, segment);

            EnsureNotReparsePoint(currentPath);
        }
    }
}
