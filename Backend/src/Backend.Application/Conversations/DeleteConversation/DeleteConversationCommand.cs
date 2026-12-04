using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Conversations.DeleteConversation;

/// <summary>Deletes a conversation of the current user with its messages.</summary>
/// <param name="Id">The identifier of the conversation.</param>
public sealed record DeleteConversationCommand(Guid Id) : IRequest<Result>;
