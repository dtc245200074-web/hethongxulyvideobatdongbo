using Media.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Media.Infrastructure.Configurations;

public sealed class VideoConfiguration : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.ToTable("Videos", table =>
            table.HasCheckConstraint(
                "CK_Videos_FileSizeBytes_Positive",
                "[FileSizeBytes] > 0"));

        builder.HasKey(video => video.Id);
        builder.Property(video => video.Id).ValueGeneratedNever();

        builder.Property(video => video.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(video => video.StoragePath)
            .HasMaxLength(1024)
            .IsRequired();

        builder.Property(video => video.ContentType)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(video => video.FileSizeBytes)
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(video => video.ReceivedAtUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.HasIndex(video => video.ReceivedAtUtc)
            .HasDatabaseName("IX_Videos_ReceivedAtUtc");
    }
}
