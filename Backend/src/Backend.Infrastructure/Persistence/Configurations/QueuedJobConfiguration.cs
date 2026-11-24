using Backend.Infrastructure.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class QueuedJobConfiguration : IEntityTypeConfiguration<QueuedJob>
{
    private const string TableName = "jobs";

    private const int TypeLength = 100;

    private const int TraceParentLength = 55;

    public void Configure(EntityTypeBuilder<QueuedJob> builder)
    {
        builder.ToTable(TableName);
        builder.Property(job => job.Id).ValueGeneratedNever();
        builder.Property(job => job.Type).HasMaxLength(TypeLength);
        builder.Property(job => job.TraceParent).HasMaxLength(TraceParentLength);
        builder.HasIndex(job => new { job.Status, job.RunAfter });
    }
}
