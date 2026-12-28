using Media.Api.Features.Videos;
using Media.Api.Options;
using Media.Infrastructure;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MediaDatabase")
    ?? throw new InvalidOperationException("Connection string 'MediaDatabase' was not found.");

var uploadOptions = builder.Configuration
    .GetSection(VideoUploadOptions.SectionName)
    .Get<VideoUploadOptions>() ?? new VideoUploadOptions();
if (uploadOptions.MaxFileSizeBytes <= 0)
{
    throw new InvalidOperationException("VideoUpload:MaxFileSizeBytes must be greater than zero.");
}

const long multipartOverheadBytes = 1_048_576;
var maxRequestBodySize = checked(uploadOptions.MaxFileSizeBytes + multipartOverheadBytes);
var storageRoot = builder.Configuration["VideoStorage:RootDirectory"];
if (string.IsNullOrWhiteSpace(storageRoot))
{
    throw new InvalidOperationException("VideoStorage:RootDirectory was not configured.");
}

var absoluteStorageRoot = Path.GetFullPath(storageRoot, builder.Environment.ContentRootPath);

builder.Services.AddMediaDatabase(connectionString);
builder.Services.AddLocalVideoFileStorage(absoluteStorageRoot);
builder.Services.Configure<VideoUploadOptions>(
    builder.Configuration.GetSection(VideoUploadOptions.SectionName));
builder.Services.AddScoped<VideoUploadValidator>();
builder.Services.AddControllers();
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = maxRequestBodySize);
builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = maxRequestBodySize);

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
