namespace Backend.Application.Common.Abstractions;

/// <summary>Stores files, such as uploaded documents, in object storage.</summary>
public interface IObjectStorage
{
    /// <summary>Stores a file under a key, replacing the file already stored under it.</summary>
    /// <param name="key">The key the file is stored under.</param>
    /// <param name="content">The content of the file, read to its end.</param>
    /// <param name="contentType">The media type of the file.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    /// <summary>Opens a stored file for reading.</summary>
    /// <param name="key">The key the file is stored under.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The content of the file, disposed by the caller; <see langword="null"/> when no file is stored under the key.</returns>
    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes a stored file; succeeds when no file is stored under the key.</summary>
    /// <param name="key">The key the file is stored under.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task DeleteAsync(string key, CancellationToken cancellationToken);
}
