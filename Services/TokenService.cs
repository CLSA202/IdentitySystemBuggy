using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IdentitySystem.Models;
using Microsoft.IdentityModel.Tokens;

namespace IdentitySystem.Services;

public class TokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user, IEnumerable<string> roles)
    {
        var jwtKey = _config["Jwt:Key"] ?? "super-secret-key-for-identity-system-2024-enterprise";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            // BUG 2: Storing user ID under "user_id" instead of ClaimTypes.NameIdentifier / "sub"
            // UsersController reads ClaimTypes.NameIdentifier or "sub" — this claim is never found,
            // so /api/users/me always returns 401 even with a valid token.
            new("user_id", user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("username", user.Username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "IdentitySystem",
            audience: _config["Jwt:Audience"] ?? "IdentitySystemClients",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
