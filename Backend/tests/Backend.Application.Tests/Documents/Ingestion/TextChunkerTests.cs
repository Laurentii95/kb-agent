using AwesomeAssertions;
using Backend.Application.Documents.Ingestion;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Application.Tests.Documents.Ingestion;

public sealed class TextChunkerTests
{
    private const int MaxLength = 200;

    private const int Overlap = 20;

    [Fact]
    public void Keeps_the_paragraphs_together_in_one_chunk_when_they_fit()
    {
        var chunks = Chunker().Split([new TextBlock("Title", 1), new TextBlock("First paragraph.", 1), new TextBlock("Second paragraph.", 2)]);

        chunks.Should().BeEquivalentTo(new[] { new TextChunk(0, "Title\n\nFirst paragraph.\n\nSecond paragraph.", 1) });
    }

    [Fact]
    public void Starts_a_new_chunk_with_the_overlap_of_the_previous_one_when_a_paragraph_does_not_fit()
    {
        var first = Words("alpha", 25);
        var second = Words("beta", 25);

        var chunks = Chunker().Split([new TextBlock(first, 1), new TextBlock(second, 2)]);

        chunks.Select(chunk => (chunk.Ordinal, chunk.Page)).Should().Equal((0, 1), (1, 2));
        chunks[0].Content.Should().Be(first);
        chunks[1].Content.Should().EndWith(second).And.StartWith("alpha");
        chunks[1].Content.Length.Should().BeLessThanOrEqualTo(MaxLength);
    }

    [Fact]
    public void Splits_a_long_paragraph_at_the_end_of_a_sentence()
    {
        var sentence = "This sentence is exactly forty chars.";
        var paragraph = string.Join(' ', Enumerable.Repeat(sentence, 10));

        var chunks = Chunker(overlap: 0).Split([new TextBlock(paragraph, null)]);

        chunks.Should().AllSatisfy(chunk => chunk.Content.Length.Should().BeLessThanOrEqualTo(MaxLength));
        chunks.Should().AllSatisfy(chunk => chunk.Content.Should().EndWith("chars."));
        string.Join(' ', chunks.Select(chunk => chunk.Content)).Should().Be(paragraph);
    }

    [Fact]
    public void Splits_a_long_word_at_the_maximum_length()
    {
        var chunks = Chunker(overlap: 0).Split([new TextBlock(new string('x', MaxLength * 2), null)]);

        chunks.Should().AllSatisfy(chunk => chunk.Content.Length.Should().BeLessThanOrEqualTo(MaxLength));
        string.Concat(chunks.Select(chunk => chunk.Content)).Should().Be(new string('x', MaxLength * 2));
    }

    [Fact]
    public void Returns_no_chunks_without_blocks()
    {
        Chunker().Split([]).Should().BeEmpty();
    }

    private static TextChunker Chunker(int overlap = Overlap) =>
        new(Options.Create(new ChunkingOptions { MaxLength = MaxLength, Overlap = overlap }));

    private static string Words(string word, int count) => string.Join(' ', Enumerable.Repeat(word, count));
}
