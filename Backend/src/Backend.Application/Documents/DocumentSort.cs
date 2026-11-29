namespace Backend.Application.Documents;

/// <summary>The orders a search of documents can be sorted in.</summary>
public enum DocumentSort
{
    CreatedAtDesc = 1,
    CreatedAtAsc = 2,
    NameAsc = 3,
    NameDesc = 4,
}
