using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class TenantLlmKeyConfiguration : IEntityTypeConfiguration<TenantLlmKey>
{
    public void Configure(EntityTypeBuilder<TenantLlmKey> builder)
    {
        builder.Property(key => key.Id).ValueGeneratedNever();
        builder.Property(key => key.KeySuffix).HasMaxLength(TenantLlmKey.SuffixLength);
        builder.HasIndex(key => new { key.TenantId, key.Provider }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(key => key.TenantId);
    }
}
