using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class MemberMonthlyUsageConfiguration : IEntityTypeConfiguration<MemberMonthlyUsage>
{
    private const int CostPrecision = 18;

    private const int CostScale = 6;

    public void Configure(EntityTypeBuilder<MemberMonthlyUsage> builder)
    {
        builder.Property(usage => usage.Id).ValueGeneratedNever();
        builder.Property(usage => usage.CostUsd).HasPrecision(CostPrecision, CostScale);
        builder.HasIndex(usage => new { usage.MembershipId, usage.Month }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(usage => usage.TenantId);
        builder.HasOne<Membership>().WithMany().HasForeignKey(usage => usage.MembershipId);
    }
}
