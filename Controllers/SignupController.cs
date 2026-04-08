using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Auth;
using ReadInTracker.API.Models;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

/// <summary>
/// Signup endpoint for Auth0 to register new users as Personnel
/// Protected by API key instead of JWT token
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SignupController(IPersonnelService svc) : ControllerBase
{
    /// <summary>
    /// Create a new Personnel record during user signup (Auth0 callback)
    /// Requires X-API-Key header for authentication
    /// </summary>
    /// <param name="dto">Personnel data from signup</param>
    /// <returns>201 Created status</returns>
    [HttpPost]
    [Authorize(Policy = "ApiKey")]
    [RequireApiKey]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Signup([FromBody] PersonnelDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            await svc.CreateAsync(dto);
            return StatusCode(StatusCodes.Status201Created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
