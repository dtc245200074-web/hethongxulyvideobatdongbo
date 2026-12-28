using Media.Core.Entities;

namespace Media.Api.Features.Videos;

public sealed record VideoResponse(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    DateTimeOffset ReceivedAtUtc)
{
    public static VideoResponse FromEntity(Video video) =>
        new(
            video.Id,
            video.OriginalFileName,
            video.ContentType,
            video.FileSizeBytes,
            video.ReceivedAtUtc);
}
