namespace Backend.Domain.Documents;

/// <summary>The file formats documents can be uploaded in.</summary>
public enum DocumentFormat : short
{
    Pdf = 1,
    Docx = 2,
    Text = 3,
    Markdown = 4,
}
