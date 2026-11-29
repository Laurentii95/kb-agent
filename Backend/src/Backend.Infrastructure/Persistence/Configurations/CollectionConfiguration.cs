using Backend.Domain.Collections;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.Property(collection => collection.Id).ValueGeneratedNever();
        builder.Property(collection => collection.Name).HasMaxLength(Collection.NameMaxLength);
        builder.Property(collection => collection.Description).HasMaxLength(Collection.DescriptionMaxLength);
        builder.Property(collection => collection.Version).IsRowVersion();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(collection => collection.TenantId);
    }
}
