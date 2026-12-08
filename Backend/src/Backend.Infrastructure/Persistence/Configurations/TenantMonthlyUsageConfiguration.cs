using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class TenantMonthlyUsageConfiguration : IEntityTypeConfiguration<TenantMonthlyUsage>
{
    private const int CostPrecision = 18;

    private const int CostScale = 6;

    public void Configure(EntityTypeBuilder<TenantMonthlyUsage> builder)
    {
        builder.Property(usage => usage.Id).ValueGeneratedNever();
        builder.Property(usage => usage.CostUsd).HasPrecision(CostPrecision, CostScale);
        builder.HasIndex(usage => new { usage.TenantId, usage.Month }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(usage => usage.TenantId);
    }
}
