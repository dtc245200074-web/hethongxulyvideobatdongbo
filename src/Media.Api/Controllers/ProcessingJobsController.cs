using Media.Api.Features.Jobs;
using Media.Core.Entities;
using Media.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Media.Api.Controllers;

[ApiController]
[Route("jobs")]
public sealed class ProcessingJobsController(MediaDbContext dbContext) : ControllerBase
{
    [HttpGet("{id:guid}", Name = nameof(GetById))]
    [ProducesResponseType<ProcessingJobResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProcessingJobResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var job = await dbContext.ProcessingJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(job => job.Id == id, cancellationToken);

        if (job is null)
        {
            return NotFound();
        }

        return Ok(ProcessingJobResponse.FromEntity(job));
    }

    [HttpPost("/videos/{videoId:guid}/jobs")]
    [Consumes("application/json")]
    [ProducesResponseType<ProcessingJobResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        Guid videoId,
        [FromBody] CreateProcessingJobRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.TaskType))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid task type",
                detail: "The requested task type is not supported.");
        }

        var videoExists = await dbContext.Videos
            .AnyAsync(video => video.Id == videoId, cancellationToken);

        if (!videoExists)
        {
            return NotFound();
        }

        var job = new ProcessingJob(videoId, request.TaskType);
        dbContext.ProcessingJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = ProcessingJobResponse.FromEntity(job);
        return CreatedAtRoute(
            nameof(GetById),
            new { id = job.Id },
            response);
    }
}
