using Backend.Agent.Tools;
using Microsoft.Extensions.AI;

namespace Backend.Agent;

/// <summary>
/// The tool the model calls to flag an expensive request before searching: the request pauses until the user confirms
/// its cost. It reads no data.
/// </summary>
internal static class ExpensiveRequestFlag
{
    /// <summary>The name of the tool.</summary>
    public const string Name = "flagExpensiveRequest";

    /// <summary>The result of a call once the user confirmed the cost.</summary>
    public const string ConfirmedResult = """{"confirmed":true}""";

    private const string Description =
        "Asks the user to confirm the cost of an expensive request. Call it alone, before any search, when answering "
        + "requires going through many or all of the documents. Once the user confirms, it returns and you go on.";

    /// <summary>The declaration sent to the model, the same on every request.</summary>
    public static readonly AIFunctionDeclaration Declaration = AgentTools.Declare<NoArguments>(Name, Description);

    private sealed record NoArguments;
}
