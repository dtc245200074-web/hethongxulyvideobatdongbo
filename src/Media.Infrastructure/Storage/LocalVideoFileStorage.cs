using Media.Core.Abstractions;

namespace Media.Infrastructure.Storage;

public sealed class LocalVideoFileStorage : IVideoFileStorage
{
    private readonly string _rootDirectory;
    private readonly string _rootDirectoryPrefix;

    public LocalVideoFileStorage(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _rootDirectory = Path.GetFullPath(rootDirectory);
        _rootDirectoryPrefix = _rootDirectory.TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
    }

    public async Task<string> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);

        if (!content.CanRead)
        {
            throw new ArgumentException("The video stream must be readable.", nameof(content));
        }

        if (extension[0] != '.' || extension.Length < 2
            || extension[1..].Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new ArgumentException("The file extension is invalid.", nameof(extension));
        }

        Directory.CreateDirectory(_rootDirectory);

        var storagePath = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var destinationPath = ResolveStoragePath(storagePath);
        var temporaryPath = destinationPath + ".tmp";
        var temporaryFileCreated = false;

        try
        {
            await using (var destination = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                temporaryFileCreated = true;
                await content.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }

            File.Move(temporaryPath, destinationPath);
            return storagePath;
        }
        finally
        {
            if (temporaryFileCreated && File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public Task DeleteAsync(string storagePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = ResolveStoragePath(storagePath);
        File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private string ResolveStoragePath(string storagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);

        if (Path.IsPathRooted(storagePath) || storagePath != Path.GetFileName(storagePath))
        {
            throw new ArgumentException("The storage path must be a file name.", nameof(storagePath));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storagePath));
        if (!fullPath.StartsWith(_rootDirectoryPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The storage path is outside the configured directory.", nameof(storagePath));
        }

        return fullPath;
    }
}
