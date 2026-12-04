using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Conversations.GetConversation;

/// <summary>Reads a conversation of the current user with its messages.</summary>
/// <param name="Id">The identifier of the conversation.</param>
public sealed record GetConversationQuery(Guid Id) : IRequest<Result<ConversationDetailsDto>>;
