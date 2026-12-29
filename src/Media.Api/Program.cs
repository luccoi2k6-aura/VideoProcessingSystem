
using System.Text.Json;
using System.Text.Json.Serialization;
using Media.Api.HealthChecks;
using Media.Api.Middleware;
using Media.Api.Options;
using Media.Api.Storage;
using Media.Data;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

// ==================================================
// 1. Database Configuration
// ==================================================

var connectionString = builder.Configuration
    .GetConnectionString("MediaDatabase");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "The MediaDatabase connection string is not configured.");
}

builder.Services.AddMediaData(connectionString);

// ==================================================
// 2. JSON Configuration
// ==================================================

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy =
        JsonNamingPolicy.CamelCase;

    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(
            namingPolicy: null,
            allowIntegerValues: false));
});

// ==================================================
// 3. CORS Configuration
// ==================================================

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "No CORS origins have been configured.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("MediaWebPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// ==================================================
// 4. Storage Options Configuration
// ==================================================

builder.Services
    .AddOptions<StorageOptions>()
    .BindConfiguration(StorageOptions.SectionName)
    .PostConfigure(options =>
    {
        if (!string.IsNullOrWhiteSpace(options.RootPath))
        {
            options.RootPath = Path.GetFullPath(
                options.RootPath,
                builder.Environment.ContentRootPath);
        }
    })
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.RootPath) &&
            Path.IsPathFullyQualified(options.RootPath),
        "Storage root path must be a valid absolute path.")
    .Validate(
        options =>
        {
            string[] directories =
            [
                options.UploadsDirectory,
                options.ThumbnailsDirectory,
                options.MetadataDirectory,
                options.OutputsDirectory
            ];

            return directories.All(directory =>
                       StoragePathSecurity.IsSafeSegment(directory) &&
                       !directory.EndsWith(
                           ".uploading",
                           StringComparison.OrdinalIgnoreCase))
                   &&
                   directories.Distinct(
                       StringComparer.OrdinalIgnoreCase)
                       .Count() == directories.Length;
        },
        "Storage directories must be valid and distinct.")
    .ValidateOnStart();

// ==================================================
// 5. Upload Options Configuration
// ==================================================

builder.Services
    .AddOptions<UploadOptions>()
    .BindConfiguration(UploadOptions.SectionName)
    .Validate(
        options => options.MaxFileSizeBytes > 0 &&
                   options.MaxFileSizeBytes <=
                       long.MaxValue - 1024 * 1024,
        "Maximum upload size must be valid and greater than zero.")
    .Validate(
        options =>
            options.AllowedExtensions is { Length: > 0 } &&
            options.AllowedExtensions.All(extension =>
                !string.IsNullOrWhiteSpace(extension) &&
                extension.Length >= 2 &&
                extension.Length <= 16 &&
                extension.StartsWith('.') &&
                extension.Skip(1).All(
                    char.IsAsciiLetterOrDigit) &&
                !extension.Equals(
                    ".uploading",
                    StringComparison.OrdinalIgnoreCase)),
        "Allowed upload extensions are invalid.")
    .Validate(
        options =>
            options.AllowedContentTypes is { Length: > 0 } &&
            options.AllowedContentTypes.All(contentType =>
                !string.IsNullOrWhiteSpace(contentType) &&
                contentType.StartsWith(
                    "video/",
                    StringComparison.OrdinalIgnoreCase) &&
                contentType.Length > "video/".Length &&
                !contentType.Any(char.IsWhiteSpace) &&
                !contentType.Contains('*')),
        "Allowed upload content types are invalid.")
    .ValidateOnStart();

// ==================================================
// 6. HTTP Request and Multipart Limits
// ==================================================

var maxFileSizeBytes = builder.Configuration.GetValue<long>(
    $"{UploadOptions.SectionName}:MaxFileSizeBytes",
    100L * 1024 * 1024);

const long multipartOverheadBytes = 1024L * 1024;

if (maxFileSizeBytes <= 0 ||
    maxFileSizeBytes >
        long.MaxValue - multipartOverheadBytes)
{
    throw new InvalidOperationException(
        "The configured maximum upload size is invalid.");
}

var maxRequestBodySize =
    maxFileSizeBytes + multipartOverheadBytes;

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize =
        maxRequestBodySize;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit =
        maxRequestBodySize;
});

// ==================================================
// 7. File Storage Dependency Injection
// ==================================================

builder.Services.AddSingleton<
    IFileStorageService,
    LocalFileStorageService>();

// ==================================================
// 8. Exception Handling
// ==================================================

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<
    GlobalExceptionHandler>();

// ==================================================
// 9. Health Checks
// ==================================================

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>(
        "postgresql",
        timeout: TimeSpan.FromSeconds(5));

// ==================================================
// 10. Build Application
// ==================================================

var app = builder.Build();

// Resolve the singleton at startup to initialize
// and validate the media storage directories.

_ = app.Services.GetRequiredService<IFileStorageService>();

app.Logger.LogInformation(
    "File storage service initialized successfully.");

app.Logger.LogInformation(
    "Maximum upload file size: {MaxFileSizeBytes} bytes.",
    maxFileSizeBytes);

// ==================================================
// 11. Middleware Pipeline
// ==================================================

app.UseExceptionHandler();

app.UseStatusCodePages();

app.UseRouting();

app.UseCors("MediaWebPolicy");

// ==================================================
// 12. API Endpoints
// ==================================================

app.MapGet("/", () => Results.Ok(new
{
    service = "Media.Api",
    application = "VideoProcessingSystem",
    version = "1.0.0",
    status = "Running"
}));

app.MapHealthChecks("/health");

// ==================================================
// 13. Run Application
// ==================================================

app.Run();
