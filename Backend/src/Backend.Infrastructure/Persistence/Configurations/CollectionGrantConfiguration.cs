using Backend.Domain.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class CollectionGrantConfiguration : IEntityTypeConfiguration<CollectionGrant>
{
    public void Configure(EntityTypeBuilder<CollectionGrant> builder)
    {
        builder.Property(grant => grant.Id).ValueGeneratedNever();
        builder.HasOne<Collection>().WithMany().HasForeignKey(grant => grant.CollectionId);
        builder.HasIndex(grant => new { grant.CollectionId, grant.PrincipalType, grant.PrincipalId }).IsUnique();
        builder.HasIndex(grant => new { grant.TenantId, grant.PrincipalType, grant.PrincipalId });
    }
}
