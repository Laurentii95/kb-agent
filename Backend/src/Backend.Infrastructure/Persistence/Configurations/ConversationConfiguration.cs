using Backend.Domain.Conversations;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.Property(conversation => conversation.Id).ValueGeneratedNever();
        builder.Property(conversation => conversation.Title).HasMaxLength(Conversation.TitleMaxLength);
        builder.Property(conversation => conversation.LlmModelId).HasMaxLength(Tenant.LlmModelIdMaxLength);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(conversation => conversation.TenantId);
        builder.HasMany(conversation => conversation.Messages).WithOne().HasForeignKey(message => message.ConversationId);
        builder.Navigation(conversation => conversation.Messages).HasField("_messages");
        builder.HasIndex(conversation => new { conversation.TenantId, conversation.OwnerType, conversation.OwnerId, conversation.UpdatedAt });
    }
}
