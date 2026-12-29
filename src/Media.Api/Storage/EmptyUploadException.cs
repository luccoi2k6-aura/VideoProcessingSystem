
namespace Media.Api.Storage;

/// <summary>
/// Represents an upload that contains no data.
/// </summary>
public sealed class EmptyUploadException : IOException
{
    public EmptyUploadException()
        : base("The uploaded file is empty.")
    {
    }
}
