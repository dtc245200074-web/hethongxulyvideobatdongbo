namespace Media.Api.Options;

public sealed class VideoUploadOptions
{
    public const string SectionName = "VideoUpload";

    public long MaxFileSizeBytes { get; set; } = 524_288_000;
}
