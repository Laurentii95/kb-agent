using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(document => document.Id).ValueGeneratedNever();
        builder.Property(document => document.Name).HasMaxLength(Document.NameMaxLength);
        builder.Property(document => document.StorageKey).HasMaxLength(Document.StorageKeyMaxLength);
        builder.Property(document => document.Version).IsRowVersion();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(document => document.TenantId);
        builder.HasOne<Collection>().WithMany().HasForeignKey(document => document.CollectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(document => document.TenantId);
        builder.HasIndex(document => new { document.CollectionId, document.CreatedAt });
    }
}
