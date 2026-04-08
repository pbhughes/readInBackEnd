using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadInTracker.API.Auth;
using ReadInTracker.API.Services;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InviteController(IInvitationService inviteService) : ControllerBase
{
    /// <summary>
    /// Send an invitation email to a user to sign up
    /// Requires X-API-Key header for authentication
    /// </summary>
    /// <param name="email">Email address to invite</param>
    /// <returns>202 Accepted status</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SendInvitation([FromBody] InviteRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { error = "Email is required" });

            // Validate email format
            try
            {
                var addr = new System.Net.Mail.MailAddress(request.Email);
            }
            catch
            {
                return BadRequest(new { error = "Invalid email address" });
            }

            var success = await inviteService.SendInvitationAsync(request.Email, request.Name);

            if (!success)
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to send invitation" });

            return Accepted();
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = $"Unexpected error: {ex.Message}" });
        }
    }
}

public class InviteRequest
{
    public string? Email { get; set; }
    public string? Name { get; set; }
}
