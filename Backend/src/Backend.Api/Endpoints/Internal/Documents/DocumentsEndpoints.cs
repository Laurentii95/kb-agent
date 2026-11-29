using Backend.Application.Documents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Backend.Api.Endpoints.Internal.Documents;

/// <summary>Route table of the documents of the collections the signed-in caller has a grant on.</summary>
public static class DocumentsEndpoints
{
    /// <summary>Maps the routes of the documents group, open only to signed-in callers.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapDocuments(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/documents").WithTags("Documents").RequireAuthorization();
        var uploadLimit = UploadRequestLimit(((IEndpointRouteBuilder)api).ServiceProvider.GetRequiredService<IOptions<DocumentUploadOptions>>().Value);

        group.MapPost("/search", SearchDocuments.HandleAsync).WithName(nameof(SearchDocuments));
        group.MapGet("/{id:guid}", GetDocument.HandleAsync).WithName(nameof(GetDocument));
        group.MapPost("/", UploadDocument.HandleAsync).WithName(nameof(UploadDocument)).DisableAntiforgery().WithMetadata(uploadLimit);
        group.MapPut("/{id:guid}", UpdateDocument.HandleAsync).WithName(nameof(UpdateDocument));
        group.MapDelete("/{id:guid}", DeleteDocument.HandleAsync).WithName(nameof(DeleteDocument));
    }

    private static RequestSizeLimitAttribute UploadRequestLimit(DocumentUploadOptions options) =>
        new(options.MaxSizeBytes + UploadDocument.MultipartOverheadBytes);
}
