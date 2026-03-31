using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Models;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/projects/{projectId:int}/chat")]
[Authorize]
public class ChatController(IChatService svc) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "ReadData")]
    public async Task<IActionResult> GetMessages(int projectId) =>
        Ok(await svc.GetByProjectAsync(projectId));

    [HttpPost]
    [Authorize(Policy = "ReadData")]
    public async Task<IActionResult> PostMessage(int projectId, ChatMessageDto dto)
    {
        var msg = await svc.PostAsync(projectId, dto);
        if (msg is null)
            return StatusCode(403, "Personnel is not currently read-in to this project.");
        return CreatedAtAction(nameof(GetMessages), new { projectId }, msg);
    }

    [HttpDelete("{messageId:int}")]
    [Authorize(Policy = "WriteData")]
    public async Task<IActionResult> DeleteMessage(int projectId, int messageId)
    {
        var deleted = await svc.DeleteAsync(projectId, messageId);
        return deleted ? NoContent() : NotFound();
    }
}
