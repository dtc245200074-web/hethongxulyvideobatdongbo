using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Media.Core.Abstractions;
using Media.Infrastructure.Storage;

namespace Media.Infrastructure;

public static class MediaInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddMediaDatabase(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<MediaDbContext>(options =>
            options.UseSqlServer(connectionString));

        return services;
    }

    public static IServiceCollection AddLocalVideoFileStorage(
        this IServiceCollection services,
        string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        services.AddSingleton<IVideoFileStorage>(
            _ => new LocalVideoFileStorage(rootDirectory));

        return services;
    }
}
