using IdentitySystem.Data;
using IdentitySystem.Models;
using IdentitySystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentitySystem.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;
    private readonly AuditService _audit;

    public AuthController(AppDbContext db, TokenService tokenService, AuditService audit)
    {
        _db = db;
        _tokenService = tokenService;
        _audit = audit;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Email and password are required." });

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);

        // BUG 3: Failed login returns HTTP 200 with an error message body
        // instead of HTTP 401 — spec explicitly forbids this
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            await _audit.LogAsync("login", request.Email, ip, false, "Invalid credentials");
            return Ok(new { error = "Invalid email or password." }); // <-- should be Unauthorized()
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _tokenService.GenerateToken(user, roles);

        await _audit.LogAsync("login", user.Id.ToString(), ip, true);

        return Ok(new LoginResponse(token));
    }
}
