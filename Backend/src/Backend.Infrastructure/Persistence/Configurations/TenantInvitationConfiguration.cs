using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class TenantInvitationConfiguration : IEntityTypeConfiguration<TenantInvitation>
{
    public void Configure(EntityTypeBuilder<TenantInvitation> builder)
    {
        builder.Property(invitation => invitation.Id).ValueGeneratedNever();
        builder.Property(invitation => invitation.Email).HasMaxLength(TenantInvitation.EmailMaxLength);
        builder.Property(invitation => invitation.TokenHash).HasMaxLength(TenantInvitation.TokenHashLength).IsFixedLength();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(invitation => invitation.TenantId);
        builder.HasIndex(invitation => new { invitation.TenantId, invitation.Email });
    }
}
