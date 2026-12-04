using Backend.Domain.Agent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class AgentRequestStepConfiguration : IEntityTypeConfiguration<AgentRequestStep>
{
    public void Configure(EntityTypeBuilder<AgentRequestStep> builder)
    {
        builder.ToTable("agent_request_steps");
        builder.Property(step => step.Id).ValueGeneratedNever();
        builder.HasIndex(step => new { step.AgentRequestId, step.Ordinal }).IsUnique();
    }
}
