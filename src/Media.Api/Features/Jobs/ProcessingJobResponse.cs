using Media.Core.Entities;
using Media.Core.Enums;

namespace Media.Api.Features.Jobs;

public sealed record ProcessingJobResponse(
    Guid Id,
    Guid VideoId,
    TaskType TaskType,
    JobStatus Status,
    int ProgressPercentage,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? ErrorMessage,
    string? ResultPath,
    string? ResultMetadata)
{
    public static ProcessingJobResponse FromEntity(ProcessingJob job) =>
        new(
            job.Id,
            job.VideoId,
            job.TaskType,
            job.Status,
            job.ProgressPercentage,
            job.CreatedAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc,
            job.ErrorMessage,
            job.ResultPath,
            job.ResultMetadata);
}
