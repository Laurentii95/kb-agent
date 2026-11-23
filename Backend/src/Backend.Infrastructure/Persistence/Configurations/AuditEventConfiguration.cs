using Backend.Domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    private const int TraceIdLength = 32;

    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.Property(auditEvent => auditEvent.Id).ValueGeneratedNever();
        builder.Property(auditEvent => auditEvent.TraceId).HasMaxLength(TraceIdLength);
        builder.HasIndex(auditEvent => new { auditEvent.TenantId, auditEvent.OccurredAt });
    }
}
