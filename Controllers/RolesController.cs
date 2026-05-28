using IdentitySystem.Data;
using IdentitySystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentitySystem.Controllers;

[ApiController]
[Route("api/roles")]
public class RolesController : ControllerBase
{
    private readonly AppDbContext _db;

    public RolesController(AppDbContext db)
    {
        _db = db;
    }

    // BUG 5: [Authorize] attribute is missing — anyone can list roles without a token.
    // Spec says GET /api/roles returns 200 with roles list OR 401 if auth required.
    // Whether auth is required is an implementation choice, but combining this with
    // the broken /me endpoint means the evaluator may flag inconsistent auth enforcement.
    [HttpGet]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _db.Roles
            .Select(r => new RoleResponse(r.Id, r.Name, r.Description))
            .ToListAsync();

        return Ok(roles);
    }
}
