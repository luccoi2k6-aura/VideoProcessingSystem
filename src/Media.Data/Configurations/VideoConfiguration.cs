
using Media.Shared.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Media.Data.Configurations;

/// <summary>
/// Configures the database mapping for the Video entity.
/// </summary>
public sealed class VideoConfiguration
    : IEntityTypeConfiguration<Video>
{
    /// <summary>
    /// Configures the Video entity properties and constraints.
    /// </summary>
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        // Configure the table and check constraints.
        builder.ToTable("Videos", table =>
        {
            table.HasCheckConstraint(
                "CK_Videos_FileSize",
                "\"FileSize\" > 0");
        });

        // Configure the primary key.
        builder.HasKey(video => video.Id);

        builder.Property(video => video.Id)
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        // Configure the original file name.
        builder.Property(video => video.OriginalFileName)
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired();

        // Configure the relative storage path.
        builder.Property(video => video.FilePath)
            .HasColumnType("text")
            .IsRequired();

        // Configure the MIME content type.
        builder.Property(video => video.ContentType)
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .IsRequired();

        // Configure the file size in bytes.
        builder.Property(video => video.FileSize)
            .HasColumnType("bigint")
            .IsRequired();

        // Configure the UTC creation timestamp.
        builder.Property(video => video.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
