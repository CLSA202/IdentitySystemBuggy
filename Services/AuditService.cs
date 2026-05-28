using IdentitySystem.Data;
using IdentitySystem.Models;

namespace IdentitySystem.Services;

public class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(string action, string? userId, string? ip, bool success, string? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Action = action,
            UserId = userId,
            IpAddress = ip,
            Success = success,
            Details = details,
            Timestamp = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
