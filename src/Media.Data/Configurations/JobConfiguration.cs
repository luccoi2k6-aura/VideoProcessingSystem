
using Media.Shared.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Media.Data.Configurations;

/// <summary>
/// Configures the database mapping for the Job entity.
/// </summary>
public sealed class JobConfiguration
    : IEntityTypeConfiguration<Job>
{
    /// <summary>
    /// Configures the Job entity properties, relationships,
    /// indexes, and constraints.
    /// </summary>
    public void Configure(EntityTypeBuilder<Job> builder)
    {
        // Configure the table and check constraints.
        builder.ToTable("Jobs", table =>
        {
            table.HasCheckConstraint(
                "CK_Jobs_Progress",
                "\"Progress\" >= 0 AND \"Progress\" <= 100");

            table.HasCheckConstraint(
                "CK_Jobs_RetryCount",
                "\"RetryCount\" >= 0");

            table.HasCheckConstraint(
                "CK_Jobs_Status",
                "\"Status\" IN ('Pending', 'Queued', " +
                "'Processing', 'Completed', 'Failed')");

            table.HasCheckConstraint(
                "CK_Jobs_TaskType",
                "\"TaskType\" IN ('Thumbnail', " +
                "'Metadata', 'Transcode')");
        });

        // Configure the primary key.
        builder.HasKey(job => job.Id);

        builder.Property(job => job.Id)
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        // Configure the foreign key.
        builder.Property(job => job.VideoId)
            .HasColumnType("uuid")
            .IsRequired();

        // Configure the task type.
        builder.Property(job => job.TaskType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasColumnType("character varying(30)")
            .IsRequired();

        // Configure the processing status.
        builder.Property(job => job.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasColumnType("character varying(30)")
            .IsRequired();

        // Configure the processing progress.
        builder.Property(job => job.Progress)
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        // Configure the processing parameters.
        builder.Property(job => job.Parameters)
            .HasColumnType("jsonb")
            .IsRequired(false);

        // Configure the result file path.
        builder.Property(job => job.ResultPath)
            .HasColumnType("text")
            .IsRequired(false);

        // Configure the structured result data.
        builder.Property(job => job.ResultData)
            .HasColumnType("jsonb")
            .IsRequired(false);

        // Configure the processing error message.
        builder.Property(job => job.ErrorMessage)
            .HasColumnType("text")
            .IsRequired(false);

        // Configure the creation timestamp.
        builder.Property(job => job.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // Configure the processing start timestamp.
        builder.Property(job => job.StartedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        // Configure the processing completion timestamp.
        builder.Property(job => job.CompletedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        // Configure the last update timestamp.
        builder.Property(job => job.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // Configure the retry counter.
        builder.Property(job => job.RetryCount)
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        // Configure the processing ownership token.
        builder.Property(job => job.ProcessingToken)
            .HasColumnType("uuid")
            .IsRequired(false);

        // Configure the processing lease expiration.
        builder.Property(job => job.LeaseExpiresAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        // Configure the Video-Job relationship.
        builder.HasOne(job => job.Video)
            .WithMany(video => video.Jobs)
            .HasForeignKey(job => job.VideoId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Configure indexes for common queries.
        builder.HasIndex(job => job.VideoId)
            .HasDatabaseName("IX_Jobs_VideoId");

        builder.HasIndex(job => job.Status)
            .HasDatabaseName("IX_Jobs_Status");

        // Configure the index for pending job queries.
        builder.HasIndex(job => new
        {
            job.Status,
            job.CreatedAt
        })
        .HasDatabaseName("IX_Jobs_Status_CreatedAt");

        // Configure the index for expired lease queries.
        builder.HasIndex(job => new
        {
            job.Status,
            job.LeaseExpiresAt
        })
        .HasDatabaseName("IX_Jobs_Status_LeaseExpiresAt");
    }
}
