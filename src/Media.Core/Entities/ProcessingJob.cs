using Media.Core.Enums;

namespace Media.Core.Entities;

public sealed class ProcessingJob
{
    private ProcessingJob()
    {
    }

    public ProcessingJob(Guid videoId, TaskType taskType)
    {
        if (videoId == Guid.Empty)
        {
            throw new ArgumentException("A video ID is required.", nameof(videoId));
        }

        if (!Enum.IsDefined(taskType))
        {
            throw new ArgumentOutOfRangeException(nameof(taskType));
        }

        Id = Guid.NewGuid();
        VideoId = videoId;
        TaskType = taskType;
        Status = JobStatus.Queued;
        ProgressPercentage = 0;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid VideoId { get; private set; }

    public Video Video { get; private set; } = null!;

    public TaskType TaskType { get; private set; }

    public JobStatus Status { get; private set; }

    public int ProgressPercentage { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string? ResultPath { get; private set; }

    public string? ResultMetadata { get; private set; }

    public void Start()
    {
        if (Status != JobStatus.Queued)
        {
            throw new InvalidOperationException("Only queued jobs can be started.");
        }

        Status = JobStatus.Processing;
        StartedAtUtc = DateTimeOffset.UtcNow;
    }

    public void UpdateProgress(int progressPercentage)
    {
        if (Status != JobStatus.Processing)
        {
            throw new InvalidOperationException("Only processing jobs can update progress.");
        }

        if (progressPercentage is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(progressPercentage));
        }

        ProgressPercentage = progressPercentage;
    }

    public void Complete(string? resultPath, string? resultMetadata = null)
    {
        if (Status != JobStatus.Processing)
        {
            throw new InvalidOperationException("Only processing jobs can be completed.");
        }

        ResultPath = string.IsNullOrWhiteSpace(resultPath) ? null : resultPath.Trim();
        ResultMetadata = string.IsNullOrWhiteSpace(resultMetadata) ? null : resultMetadata.Trim();
        ProgressPercentage = 100;
        Status = JobStatus.Succeeded;
        CompletedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Fail(string errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        if (Status is not (JobStatus.Queued or JobStatus.Processing))
        {
            throw new InvalidOperationException("Only queued or processing jobs can fail.");
        }

        ErrorMessage = errorMessage.Trim();
        Status = JobStatus.Failed;
        CompletedAtUtc = DateTimeOffset.UtcNow;
    }
}
