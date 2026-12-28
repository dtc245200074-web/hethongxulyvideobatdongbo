using System.Buffers.Binary;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Media.Api.Options;

namespace Media.Api.Features.Videos;

public sealed class VideoUploadValidator
{
    private static readonly byte[] EbmlSignature = [0x1A, 0x45, 0xDF, 0xA3];

    private static readonly IReadOnlyDictionary<string, string> SupportedFormats =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".mp4"] = "video/mp4",
            [".mov"] = "video/quicktime",
            [".avi"] = "video/x-msvideo",
            [".mkv"] = "video/x-matroska",
            [".webm"] = "video/webm"
        };

    private readonly long _maxFileSizeBytes;

    public VideoUploadValidator(IOptions<VideoUploadOptions> options)
    {
        _maxFileSizeBytes = options.Value.MaxFileSizeBytes;
        if (_maxFileSizeBytes <= 0)
        {
            throw new InvalidOperationException("The maximum video upload size must be greater than zero.");
        }
    }

    public async Task<VideoUploadValidationResult> ValidateAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status400BadRequest,
                "A video file is required.");
        }

        if (file.Length == 0)
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status400BadRequest,
                "The uploaded file is empty.");
        }

        if (file.Length > _maxFileSizeBytes)
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status413PayloadTooLarge,
                $"The uploaded file exceeds the {_maxFileSizeBytes}-byte limit.");
        }

        var originalFileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > 255)
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status400BadRequest,
                "The file name is missing or exceeds 255 characters.");
        }

        var extension = Path.GetExtension(originalFileName);
        if (!SupportedFormats.TryGetValue(extension, out var contentType))
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status400BadRequest,
                "Supported video formats are MP4, MOV, AVI, MKV, and WebM.");
        }

        var header = new byte[16];
        await using var stream = file.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = await stream.ReadAsync(header.AsMemory(bytesRead), cancellationToken);
            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

        if (!HasExpectedSignature(extension, header.AsSpan(0, bytesRead), file.Length))
        {
            return VideoUploadValidationResult.Invalid(
                StatusCodes.Status400BadRequest,
                "The file contents do not match the selected video format.");
        }

        return VideoUploadValidationResult.Valid(
            new ValidatedVideoFile(
                originalFileName,
                extension,
                contentType,
                file.Length));
    }

    private static bool HasExpectedSignature(
        string extension,
        ReadOnlySpan<byte> header,
        long fileSizeBytes)
    {
        return extension.ToLowerInvariant() switch
        {
            ".mp4" or ".mov" => HasFtypContainer(header, fileSizeBytes),
            ".avi" => HasAviContainer(header, fileSizeBytes),
            ".mkv" or ".webm" =>
                header.Length >= 4
                && fileSizeBytes > 4
                && header[..4].SequenceEqual(EbmlSignature),
            _ => false
        };
    }

    private static bool HasFtypContainer(ReadOnlySpan<byte> header, long fileSizeBytes)
    {
        if (header.Length < 16 || !header.Slice(4, 4).SequenceEqual("ftyp"u8))
        {
            return false;
        }

        var boxSize = BinaryPrimitives.ReadUInt32BigEndian(header[..4]);
        return boxSize >= 16 && boxSize <= fileSizeBytes;
    }

    private static bool HasAviContainer(ReadOnlySpan<byte> header, long fileSizeBytes)
    {
        if (header.Length < 12
            || !header[..4].SequenceEqual("RIFF"u8)
            || !header.Slice(8, 4).SequenceEqual("AVI "u8))
        {
            return false;
        }

        var riffSize = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(4, 4));
        return riffSize >= 4 && riffSize <= fileSizeBytes - 8;
    }
}

public sealed record ValidatedVideoFile(
    string OriginalFileName,
    string Extension,
    string ContentType,
    long FileSizeBytes);

public sealed record VideoUploadValidationResult(
    int? StatusCode,
    string? ErrorMessage,
    ValidatedVideoFile? VideoFile)
{
    public bool IsValid => VideoFile is not null;

    public static VideoUploadValidationResult Invalid(int statusCode, string errorMessage) =>
        new(statusCode, errorMessage, null);

    public static VideoUploadValidationResult Valid(ValidatedVideoFile videoFile) =>
        new(null, null, videoFile);
}
