using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ReadData")]
public class AuditController(IAuditService svc) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 50) => Ok(await svc.GetPagedAsync(page, pageSize));
    [HttpGet("entity/{entityType}/{entityId}")] public async Task<IActionResult> ByEntity(string entityType, int entityId) => Ok(await svc.GetByEntityAsync(entityType, entityId));
    [HttpGet("action/{actionName}")] public async Task<IActionResult> ByAction(string actionName, [FromQuery] int page = 1, [FromQuery] int pageSize = 50) => Ok(await svc.GetByActionAsync(actionName, page, pageSize));
}
