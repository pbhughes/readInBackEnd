using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Models;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController(IProjectService svc) : ControllerBase
{
    [HttpGet]    [Authorize(Policy = "ReadData")]  public async Task<IActionResult> GetAll() => Ok(await svc.GetAllAsync());
    [HttpGet("{id}")] [Authorize(Policy = "ReadData")] public async Task<IActionResult> Get(int id) { var p = await svc.GetByIdAsync(id); return p is null ? NotFound() : Ok(p); }
    [HttpPost]   [Authorize(Policy = "WriteData")] public async Task<IActionResult> Create(ProjectDto dto) { var c = await svc.CreateAsync(dto); return CreatedAtAction(nameof(Get), new { id = c.Id }, c); }
    [HttpPut("{id}")] [Authorize(Policy = "WriteData")] public async Task<IActionResult> Update(int id, ProjectDto dto) { var u = await svc.UpdateAsync(id, dto); return u is null ? NotFound() : Ok(u); }
    [HttpDelete("{id}")] [Authorize(Policy = "WriteData")] public async Task<IActionResult> Deactivate(int id) { var ok = await svc.DeactivateAsync(id); return ok ? NoContent() : NotFound(); }
}
