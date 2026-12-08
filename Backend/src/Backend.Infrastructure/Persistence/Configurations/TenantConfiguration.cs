using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    private const int UsageLimitPrecision = 12;

    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.Property(tenant => tenant.Id).ValueGeneratedNever();
        builder.Property(tenant => tenant.Name).HasMaxLength(Tenant.NameMaxLength);
        builder.Property(tenant => tenant.DefaultLlmModelId).HasMaxLength(Tenant.LlmModelIdMaxLength);
        builder.Property(tenant => tenant.EnabledLlmModelIds).HasDefaultValueSql("'{}'");
        builder.Property(tenant => tenant.MonthlyUsageLimitUsd).HasPrecision(UsageLimitPrecision, Tenant.UsageLimitDecimals);
    }
}
