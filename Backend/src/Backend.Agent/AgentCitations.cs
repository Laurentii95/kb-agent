using System.Text.RegularExpressions;

namespace Backend.Agent;

/// <summary>The citations the model writes in its answers.</summary>
internal static partial class AgentCitations
{
    /// <summary>
    /// Keeps the citations of documents the request retrieved and removes the others, which the model invented or
    /// garbled.
    /// </summary>
    /// <param name="text">The answer of the model.</param>
    /// <param name="retrieved">Tells whether the request retrieved a document.</param>
    /// <returns>The answer with only valid citations, and the documents it cites in the order they are first cited.</returns>
    public static (string Text, IReadOnlyList<Guid> Cited) Extract(string text, Func<Guid, bool> retrieved)
    {
        var cited = new List<Guid>();
        var kept = CitationMarker().Replace(text, marker =>
        {
            if (!Guid.TryParse(marker.Groups[1].ValueSpan.Trim(), out var documentId) || !retrieved(documentId))
            {
                return string.Empty;
            }

            if (!cited.Contains(documentId))
            {
                cited.Add(documentId);
            }

            return $"[[{documentId}]]";
        });
        return (kept, cited);
    }

    [GeneratedRegex(@"\[\[([^\[\]]*)\]\]")]
    private static partial Regex CitationMarker();
}
