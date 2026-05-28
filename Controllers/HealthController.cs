using Microsoft.AspNetCore.Mvc;

namespace IdentitySystem.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    // BUG 6: /health is mapped to /api/health instead of /health
    // Evaluator hits GET /health and gets 404
    [HttpGet("/api/health")]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
