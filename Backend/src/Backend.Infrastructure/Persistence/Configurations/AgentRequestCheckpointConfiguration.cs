using Backend.Domain.Agent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class AgentRequestCheckpointConfiguration : IEntityTypeConfiguration<AgentRequestCheckpoint>
{
    public void Configure(EntityTypeBuilder<AgentRequestCheckpoint> builder)
    {
        builder.ToTable("agent_request_checkpoints");
        builder.Property(checkpoint => checkpoint.Id).ValueGeneratedNever();
        builder.HasOne<AgentRequest>().WithOne().HasForeignKey<AgentRequestCheckpoint>(checkpoint => checkpoint.AgentRequestId);
        builder.HasIndex(checkpoint => new { checkpoint.TenantId, checkpoint.ExpiresAt });
    }
}
