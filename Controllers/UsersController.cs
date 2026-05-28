using IdentitySystem.Data;
using IdentitySystem.Models;
using IdentitySystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IdentitySystem.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public UsersController(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Username, email, and password are required." });

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var exists = await _db.Users.AnyAsync(u => u.Email == request.Email || u.Username == request.Username);
        if (exists)
            return Conflict(new { error = "A user with that email or username already exists." });

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var userRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "User");
        if (userRole != null)
        {
            _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = userRole.Id });
            await _db.SaveChangesAsync();
        }

        await _audit.LogAsync("register", user.Id.ToString(), ip, true);

        // BUG 4: Returns 200 OK instead of 201 Created as required by the spec
        return Ok(new { id = user.Id, username = user.Username, email = user.Email });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        // BUG 2 (downstream effect): Token has "user_id" claim but we look for
        // NameIdentifier / "sub" — this will always be null, causing 401
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { error = "Invalid token." });

        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);

        if (user == null)
            return Unauthorized(new { error = "User not found or inactive." });

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();

        return Ok(new UserResponse(user.Id, user.Username, user.Email, roles, user.CreatedAt));
    }
}
