using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Backend.Agent.Tools;

/// <summary>The declaration of the tools and the reading of their arguments.</summary>
internal static class AgentTools
{
    /// <summary>The result of a call whose arguments do not match the parameters of the tool.</summary>
    public const string InvalidArguments = "The arguments do not match the parameters of the tool.";

    /// <summary>Declares a tool whose parameters are the properties of its arguments type.</summary>
    /// <param name="name">The name of the tool.</param>
    /// <param name="description">What the tool does, for the model.</param>
    /// <typeparam name="TArguments">The arguments of the tool.</typeparam>
    /// <returns>The declaration sent to the model.</returns>
    public static AIFunctionDeclaration Declare<TArguments>(string name, string description) =>
        AIFunctionFactory.CreateDeclaration(
            name, description, AIJsonUtilities.CreateJsonSchema(typeof(TArguments), serializerOptions: AgentJson.Options));

    /// <summary>Reads the arguments written by the model.</summary>
    /// <param name="arguments">The arguments, as JSON.</param>
    /// <typeparam name="TArguments">The arguments of the tool.</typeparam>
    /// <returns>The arguments, or <see langword="null"/> when they do not match the parameters of the tool.</returns>
    public static TArguments? Read<TArguments>(JsonElement arguments)
        where TArguments : class
    {
        try
        {
            return arguments.Deserialize<TArguments>(AgentJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
