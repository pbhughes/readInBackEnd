using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ReadInTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserInfoController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var sub   = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst("email")?.Value ?? User.FindFirst("https://readintracker/email")?.Value;
        var perms = User.FindAll("permissions").Select(c => c.Value).ToList();
        return Ok(new { sub, email, permissions = perms, isAdmin = perms.Contains("write:data"), isViewer = perms.Contains("read:data") });
    }
}
