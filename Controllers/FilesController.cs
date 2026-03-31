using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FilesController(IFileStorageService svc, IProjectService projectSvc, IChatService chatSvc, IAuditService audit) : ControllerBase
{
    private string Actor => User.Identity?.Name ?? "anonymous";

    // ── Container management ────────────────────────────────────────────────

    [HttpGet("containers/project/{projectId:int}")]
    [Authorize(Policy = "ReadData")]
    public async Task<IActionResult> GetContainer(int projectId)
    {
        var container = await svc.GetProjectContainerAsync(projectId);
        return container is null ? NotFound() : Ok(container);
    }

    [HttpPost("containers/project/{projectId:int}")]
    [Authorize(Policy = "WriteData")]
    public async Task<IActionResult> CreateContainer(int projectId)
    {
        var project = await projectSvc.GetByIdAsync(projectId);
        if (project is null)
            return NotFound($"Project {projectId} not found.");

        var container = await svc.CreateProjectContainerAsync(projectId, project.CodeWord);
        await audit.LogAsync("CREATE", "FileContainer", projectId, Actor,
            $"Created storage container '{container.ContainerName}' for project {project.CodeWord}");

        var status = container.Created ? 201 : 200;
        return StatusCode(status, container);
    }

    [HttpDelete("containers/project/{projectId:int}")]
    [Authorize(Policy = "WriteData")]
    public async Task<IActionResult> DeleteContainer(int projectId)
    {
        var deleted = await svc.DeleteProjectContainerAsync(projectId);
        if (!deleted) return NotFound();

        await audit.LogAsync("DELETE", "FileContainer", projectId, Actor,
            $"Deleted storage container for project {projectId}");
        return NoContent();
    }

    // ── Blob operations ─────────────────────────────────────────────────────

    [HttpGet("{container}")]
    [Authorize(Policy = "ReadData")]
    public async Task<IActionResult> List(string container)
    {
        var files = await svc.ListAsync(container);
        TryParseProjectContainer(container, out var projectId);
        await audit.LogAsync("LIST", "FileStorage", projectId, Actor,
            $"Listed files in container '{container}'");
        return Ok(files);
    }

    [HttpGet("{container}/{**blobName}")]
    [Authorize(Policy = "ReadData")]
    public async Task<IActionResult> Download(string container, string blobName)
    {
        try
        {
            var (stream, contentType) = await svc.DownloadAsync(container, blobName);
            TryParseProjectContainer(container, out var projectId);
            await audit.LogAsync("DOWNLOAD", "FileStorage", projectId, Actor,
                $"Downloaded '{blobName}' from container '{container}'");
            return File(stream, contentType, blobName);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return NotFound();
        }
    }

    [HttpPost("{container}")]
    [HttpPost("{container}/{**blobName}")]
    [Authorize(Policy = "WriteData")]
    public async Task<IActionResult> Upload(string container, IFormFile file, [FromForm] int? personnelId = null, string? blobName = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        var name = !string.IsNullOrWhiteSpace(blobName) ? blobName : Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest("Could not determine a blob name. Provide one in the URL or ensure the file has a name.");

        await using var stream = file.OpenReadStream();
        var uri = await svc.UploadAsync(container, name, stream, file.ContentType);

        TryParseProjectContainer(container, out var projectId);
        var actor = personnelId.HasValue ? personnelId.Value.ToString() : Actor;
        await audit.LogAsync("UPLOAD", "FileStorage", projectId, actor,
            $"Uploaded '{name}' ({file.ContentType}, {file.Length:N0} bytes) to container '{container}'");

        if (personnelId.HasValue && projectId > 0)
        {
            await chatSvc.PostAsync(projectId, new Models.ChatMessageDto(
                personnelId.Value,
                $"Uploaded file: {name}"));
        }

        return Created(uri, new { container, blobName = name, uri });
    }

    [HttpDelete("{container}/{**blobName}")]
    [Authorize(Policy = "WriteData")]
    public async Task<IActionResult> Delete(string container, string blobName)
    {
        var deleted = await svc.DeleteAsync(container, blobName);
        if (!deleted) return NotFound();

        TryParseProjectContainer(container, out var projectId);
        await audit.LogAsync("DELETE", "FileStorage", projectId, Actor,
            $"Deleted '{blobName}' from container '{container}'");
        return NoContent();
    }

    private static bool TryParseProjectContainer(string container, out int projectId)
    {
        projectId = 0;
        var sanitized = FileStorageService.SanitizeContainerName(container);
        if (!sanitized.StartsWith("project-")) return false;
        return int.TryParse(sanitized["project-".Length..], out projectId);
    }
}
