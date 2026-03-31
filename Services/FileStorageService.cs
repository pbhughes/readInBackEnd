using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ReadInTracker.API.Services;

public interface IFileStorageService
{
    // Container management
    Task<ContainerDto> CreateProjectContainerAsync(int projectId, string projectCodeWord);
    Task<ContainerDto?> GetProjectContainerAsync(int projectId);
    Task<bool> DeleteProjectContainerAsync(int projectId);

    // Blob operations
    Task<IEnumerable<FileItemDto>> ListAsync(string containerName);
    Task<(Stream Content, string ContentType)> DownloadAsync(string containerName, string blobName);
    Task<string> UploadAsync(string containerName, string blobName, Stream data, string contentType);
    Task<bool> DeleteAsync(string containerName, string blobName);
}

public record ContainerDto(string ContainerName, string Uri, bool Created, IDictionary<string, string> Metadata);
public record FileItemDto(string Name, long SizeBytes, string ContentType, DateTimeOffset? LastModified);

public class FileStorageService(BlobServiceClient blobClient) : IFileStorageService
{
    private static string ContainerName(int projectId) => $"project-{projectId}";

    /// <summary>
    /// Sanitizes a string to meet Azure Blob container naming rules:
    /// lowercase, alphanumeric + hyphens, 3–63 chars, no leading/trailing hyphens.
    /// </summary>
    public static string SanitizeContainerName(string name)
    {
        var sanitized = name.ToLowerInvariant();
        sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, @"[^a-z0-9\-]", "-");
        sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, @"-{2,}", "-");
        sanitized = sanitized.Trim('-');
        if (sanitized.Length < 3) sanitized = sanitized.PadRight(3, '0');
        if (sanitized.Length > 63) sanitized = sanitized[..63].TrimEnd('-');
        return sanitized;
    }

    private async Task<BlobContainerClient> GetOrCreateContainerAsync(string containerName)
    {
        var safeName = SanitizeContainerName(containerName);
        var container = blobClient.GetBlobContainerClient(safeName);
        await container.CreateIfNotExistsAsync(PublicAccessType.None);
        return container;
    }

    private BlobContainerClient GetExistingContainer(string containerName)
    {
        var safeName = SanitizeContainerName(containerName);
        return blobClient.GetBlobContainerClient(safeName);
    }

    public async Task<ContainerDto> CreateProjectContainerAsync(int projectId, string projectCodeWord)
    {
        var name = ContainerName(projectId);
        var container = blobClient.GetBlobContainerClient(name);
        var response = await container.CreateIfNotExistsAsync(PublicAccessType.None, new Dictionary<string, string>
        {
            ["projectId"]       = projectId.ToString(),
            ["projectCodeWord"] = projectCodeWord
        });
        var created = response is not null;

        var props = await container.GetPropertiesAsync();
        return new ContainerDto(name, container.Uri.ToString(), created, props.Value.Metadata);
    }

    public async Task<ContainerDto?> GetProjectContainerAsync(int projectId)
    {
        var name = ContainerName(projectId);
        var container = blobClient.GetBlobContainerClient(name);
        if (!await container.ExistsAsync())
            return null;

        var props = await container.GetPropertiesAsync();
        return new ContainerDto(name, container.Uri.ToString(), false, props.Value.Metadata);
    }

    public async Task<bool> DeleteProjectContainerAsync(int projectId)
    {
        var container = blobClient.GetBlobContainerClient(ContainerName(projectId));
        var response = await container.DeleteIfExistsAsync();
        return response.Value;
    }

    public async Task<IEnumerable<FileItemDto>> ListAsync(string containerName)
    {
        var container = await GetOrCreateContainerAsync(containerName);
        var items = new List<FileItemDto>();
        await foreach (var blob in container.GetBlobsAsync())
        {
            items.Add(new FileItemDto(
                blob.Name,
                blob.Properties.ContentLength ?? 0,
                blob.Properties.ContentType ?? "application/octet-stream",
                blob.Properties.LastModified));
        }
        return items;
    }

    public async Task<(Stream Content, string ContentType)> DownloadAsync(string containerName, string blobName)
    {
        var container = GetExistingContainer(containerName);
        var blob = container.GetBlobClient(blobName);
        var ms = new MemoryStream();
        await blob.DownloadToAsync(ms);
        ms.Position = 0;
        var props = await blob.GetPropertiesAsync();
        var contentType = props.Value.ContentType ?? "application/octet-stream";
        return (ms, contentType);
    }

    public async Task<string> UploadAsync(string containerName, string blobName, Stream data, string contentType)
    {
        var container = await GetOrCreateContainerAsync(containerName);
        var blob = container.GetBlobClient(blobName);
        await blob.UploadAsync(data, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        });
        return blob.Uri.ToString();
    }

    public async Task<bool> DeleteAsync(string containerName, string blobName)
    {
        var container = GetExistingContainer(containerName);
        var response = await container.GetBlobClient(blobName).DeleteIfExistsAsync();
        return response.Value;
    }
}
