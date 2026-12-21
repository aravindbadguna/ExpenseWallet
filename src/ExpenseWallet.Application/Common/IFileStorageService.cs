namespace ExpenseWallet.Application.Common;

public interface IFileStorageService
{
    Task<string> UploadAsync(
        Stream content,
        string contentType,
        string fileExtension,
        string folder,
        CancellationToken ct = default);

    Task<Stream?> DownloadAsync(
        string storageKey,
        CancellationToken ct = default);

    Task DeleteAsync(
        string storageKey,
        CancellationToken ct = default);
}