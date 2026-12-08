using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class MemberLlmAccessConfiguration : IEntityTypeConfiguration<MemberLlmAccess>
{
    private const int UsageLimitPrecision = 12;

    public void Configure(EntityTypeBuilder<MemberLlmAccess> builder)
    {
        builder.ToTable("member_llm_access");
        builder.Property(access => access.Id).ValueGeneratedNever();
        builder.Property(access => access.MonthlyUsageLimitUsd).HasPrecision(UsageLimitPrecision, Tenant.UsageLimitDecimals);
        builder.HasIndex(access => access.MembershipId).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(access => access.TenantId);
        builder.HasOne<Membership>().WithMany().HasForeignKey(access => access.MembershipId);
    }
}
