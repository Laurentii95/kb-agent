using Backend.Domain.Agent;
using Backend.Domain.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.ToTable("conversation_messages");
        builder.Property(message => message.Id).ValueGeneratedNever();
        builder.HasOne<AgentRequest>().WithMany().HasForeignKey(message => message.AgentRequestId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(message => new { message.ConversationId, message.CreatedAt });
        builder.HasIndex(message => message.AgentRequestId);
    }
}
