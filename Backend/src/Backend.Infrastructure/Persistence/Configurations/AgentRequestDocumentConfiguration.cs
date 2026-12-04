using Backend.Domain.Agent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class AgentRequestDocumentConfiguration : IEntityTypeConfiguration<AgentRequestDocument>
{
    public void Configure(EntityTypeBuilder<AgentRequestDocument> builder)
    {
        builder.ToTable("agent_request_documents");
        builder.Property(document => document.Id).ValueGeneratedNever();
        builder.HasIndex(document => new { document.AgentRequestId, document.DocumentId, document.Access }).IsUnique();
    }
}
