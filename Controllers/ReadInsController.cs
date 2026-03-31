using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Models;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReadInsController(IReadInService svc) : ControllerBase
{
    [HttpGet("project/{projectId}")] [Authorize(Policy = "ReadData")]  public async Task<IActionResult> ByProject(int projectId) => Ok(await svc.GetByProjectAsync(projectId));
    [HttpGet("person/{personnelId}")] [Authorize(Policy = "ReadData")] public async Task<IActionResult> ByPerson(int personnelId) => Ok(await svc.GetByPersonnelAsync(personnelId));
    [HttpGet("{id}")] [Authorize(Policy = "ReadData")] public async Task<IActionResult> Get(int id) { var r = await svc.GetByIdAsync(id); return r is null ? NotFound() : Ok(r); }
    [HttpPost] [Authorize(Policy = "WriteData")] public async Task<IActionResult> Create(ReadInDto dto) { var c = await svc.CreateAsync(dto); return c is null ? BadRequest("Already read in, or entity not found.") : CreatedAtAction(nameof(Get), new { id = c.Id }, c); }
    [HttpPatch("{id}/readout")] [Authorize(Policy = "WriteData")] public async Task<IActionResult> ReadOut(int id, [FromBody] ReadOutDto dto) { var ok = await svc.ReadOutAsync(id, dto.AuthorizedBy, dto.Notes); return ok ? NoContent() : NotFound(); }
    [HttpDelete("{id}")] [Authorize(Policy = "WriteData")] public async Task<IActionResult> Delete(int id) { var ok = await svc.DeleteAsync(id); return ok ? NoContent() : NotFound(); }
}
