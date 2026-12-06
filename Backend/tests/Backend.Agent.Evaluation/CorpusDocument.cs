namespace Backend.Agent.Evaluation;

/// <summary>A document of the corpus, as it is uploaded.</summary>
/// <param name="Name">The file name of the document, which the cases name as expected source.</param>
/// <param name="Format">The format of the file.</param>
/// <param name="Content">The content of the file.</param>
internal sealed record CorpusDocument(string Name, Domain.Documents.DocumentFormat Format, byte[] Content);
