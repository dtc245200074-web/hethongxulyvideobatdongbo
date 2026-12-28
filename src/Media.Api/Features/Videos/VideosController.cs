using System.Data.Common;
using Media.Api.Features.Videos;
using Media.Core.Abstractions;
using Media.Core.Entities;
using Media.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Media.Api.Controllers;

[ApiController]
[Route("videos")]
public sealed class VideosController(
    MediaDbContext dbContext,
    IVideoFileStorage videoFileStorage,
    VideoUploadValidator uploadValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VideoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VideoResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var videos = await dbContext.Videos
            .AsNoTracking()
            .OrderByDescending(video => video.ReceivedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(videos.Select(VideoResponse.FromEntity).ToList());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<VideoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VideoResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var video = await dbContext.Videos
            .AsNoTracking()
            .FirstOrDefaultAsync(video => video.Id == id, cancellationToken);

        if (video is null)
        {
            return NotFound();
        }

        return Ok(VideoResponse.FromEntity(video));
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<VideoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Upload(
        [FromForm(Name = "file")] IFormFile? file,
        CancellationToken cancellationToken)
    {
        var validation = await uploadValidator.ValidateAsync(file, cancellationToken);
        if (!validation.IsValid)
        {
            return Problem(
                statusCode: validation.StatusCode,
                title: "Video upload validation failed",
                detail: validation.ErrorMessage);
        }

        var validatedFile = validation.VideoFile!;
        await using var content = file!.OpenReadStream();
        var storagePath = await videoFileStorage.SaveAsync(
            content,
            validatedFile.Extension,
            cancellationToken);

        var video = new Video(
            validatedFile.OriginalFileName,
            storagePath,
            validatedFile.ContentType,
            validatedFile.FileSizeBytes);

        dbContext.Videos.Add(video);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (
            exception is DbUpdateException
            or DbException
            or OperationCanceledException
            || exception is InvalidOperationException { InnerException: DbException })
        {
            try
            {
                await videoFileStorage.DeleteAsync(storagePath, CancellationToken.None);
            }
            catch (Exception cleanupException) when (
                cleanupException is IOException or UnauthorizedAccessException)
            {
                throw new AggregateException(
                    "Saving video metadata failed and the uploaded file could not be removed.",
                    exception,
                    cleanupException);
            }

            throw;
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = video.Id },
            VideoResponse.FromEntity(video));
    }
}
