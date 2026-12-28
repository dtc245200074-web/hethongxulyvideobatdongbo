using Media.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Media.Infrastructure.Configurations;

public sealed class ProcessingJobConfiguration : IEntityTypeConfiguration<ProcessingJob>
{
    public void Configure(EntityTypeBuilder<ProcessingJob> builder)
    {
        builder.ToTable("ProcessingJobs", table =>
            table.HasCheckConstraint(
                "CK_ProcessingJobs_ProgressPercentage_Range",
                "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100"));

        builder.HasKey(job => job.Id);
        builder.Property(job => job.Id).ValueGeneratedNever();

        builder.Property(job => job.VideoId).IsRequired();

        builder.Property(job => job.TaskType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(job => job.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(job => job.ProgressPercentage)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(job => job.CreatedAtUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.Property(job => job.StartedAtUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(job => job.CompletedAtUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(job => job.ErrorMessage)
            .HasMaxLength(4000);

        builder.Property(job => job.ResultPath)
            .HasMaxLength(1024);

        builder.Property(job => job.ResultMetadata)
            .HasColumnType("nvarchar(max)");

        builder.HasOne(job => job.Video)
            .WithMany(video => video.Jobs)
            .HasForeignKey(job => job.VideoId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.HasIndex(job => new { job.VideoId, job.CreatedAtUtc })
            .HasDatabaseName("IX_ProcessingJobs_VideoId_CreatedAtUtc");

        builder.HasIndex(job => new { job.Status, job.CreatedAtUtc })
            .HasDatabaseName("IX_ProcessingJobs_Status_CreatedAtUtc");
    }
}
