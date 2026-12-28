using Media.Core.Enums;

namespace Media.Api.Features.Jobs;

public sealed record CreateProcessingJobRequest(TaskType TaskType);
