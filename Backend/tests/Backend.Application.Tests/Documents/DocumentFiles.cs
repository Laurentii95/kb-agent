using System.Text;
using Backend.Application.Documents.UploadDocument;

namespace Backend.Application.Tests.Documents;

/// <summary>Files to upload in tests, with content that matches or contradicts their extension.</summary>
public static class DocumentFiles
{
    /// <summary>The content of a minimal PDF file.</summary>
    public static readonly byte[] PdfContent = Encoding.ASCII.GetBytes("%PDF-1.7\n%test\n");

    /// <summary>Creates a file to upload.</summary>
    /// <param name="name">The name of the file, with its extension.</param>
    /// <param name="content">The content of the file.</param>
    /// <returns>The file, with its size taken from the content.</returns>
    public static UploadedFile Create(string name, byte[] content) => new(name, content.Length, new MemoryStream(content));

    /// <summary>Creates a text file to upload.</summary>
    /// <param name="name">The name of the file, with its extension.</param>
    /// <param name="text">The text of the file.</param>
    /// <returns>The file, with its size taken from the text.</returns>
    public static UploadedFile Text(string name, string text) => Create(name, Encoding.UTF8.GetBytes(text));
}
