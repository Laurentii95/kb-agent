using Backend.Domain.Agent;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class AgentRequestConfiguration : IEntityTypeConfiguration<AgentRequest>
{
    public void Configure(EntityTypeBuilder<AgentRequest> builder)
    {
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.ModelId).HasMaxLength(Tenant.LlmModelIdMaxLength);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(request => request.TenantId);
        builder.HasMany(request => request.Steps).WithOne().HasForeignKey(step => step.AgentRequestId);
        builder.HasMany(request => request.Documents).WithOne().HasForeignKey(document => document.AgentRequestId);
        builder.Navigation(request => request.Steps).HasField("_steps");
        builder.Navigation(request => request.Documents).HasField("_documents");
        builder.HasIndex(request => new { request.TenantId, request.StartedAt });
        builder.HasIndex(request => new { request.TenantId, request.ActorType, request.ActorId, request.StartedAt });
    }
}
