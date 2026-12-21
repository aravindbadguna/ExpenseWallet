using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using ExpenseWallet.Application.Common;
using ExpenseWallet.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

namespace ExpenseWallet.Infrastructure.Storage;

public class AzureBlobStorageService : IFileStorageService
{
    private readonly BlobContainerClient _containerClient;

    public AzureBlobStorageService(IConfiguration configuration)
    {
        var connectionString = configuration["Storage:AzureBlobConnectionString"]
            ?? throw new InvalidOperationException("Storage:AzureBlobConnectionString is not configured.");
        var containerName = configuration["Storage:ContainerName"] ?? "receipts";

        var serviceClient = new BlobServiceClient(connectionString);
        _containerClient = serviceClient.GetBlobContainerClient(containerName);
    }

    public async Task<string> UploadAsync(
        Stream content,
        string contentType,
        string fileExtension,
        string folder,
        CancellationToken ct = default)
    {
        await _containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);

        var blobName = $"{folder.Trim('/')}/{Guid.NewGuid():N}{fileExtension}";
        var blobClient = _containerClient.GetBlobClient(blobName);

        var headers = new BlobHttpHeaders { ContentType = contentType };
        await blobClient.UploadAsync(content, new BlobUploadOptions { HttpHeaders = headers }, ct);

        return blobName;
    }

    public async Task<Stream?> DownloadAsync(string storageKey, CancellationToken ct = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);

        try
        {
            var response = await blobClient.DownloadStreamingAsync(cancellationToken: ct);
            return response.Value.Content;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        await blobClient.DeleteIfExistsAsync(cancellationToken: ct);
    }
}