namespace Media.Core.Entities;

public sealed class Video
{
    private Video()
    {
        OriginalFileName = string.Empty;
        StoragePath = string.Empty;
        ContentType = string.Empty;
    }

    public Video(
        string originalFileName,
        string storagePath,
        string contentType,
        long fileSizeBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        if (fileSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fileSizeBytes));
        }

        Id = Guid.NewGuid();
        OriginalFileName = originalFileName.Trim();
        StoragePath = storagePath.Trim();
        ContentType = contentType.Trim();
        FileSizeBytes = fileSizeBytes;
        ReceivedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }

    public string OriginalFileName { get; private set; }

    public string StoragePath { get; private set; }

    public string ContentType { get; private set; }

    public long FileSizeBytes { get; private set; }

    public DateTimeOffset ReceivedAtUtc { get; private set; }

    public ICollection<ProcessingJob> Jobs { get; private set; } = new List<ProcessingJob>();
}
