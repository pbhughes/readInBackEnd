using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Data;
using ReadInTracker.API.Models;

namespace ReadInTracker.API.Services;

public interface IAuditService
{
    Task LogAsync(string action, string entityType, int entityId, string performedBy, string details);
    Task<IEnumerable<AuditLog>> GetPagedAsync(int page, int pageSize);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, int entityId);
    Task<IEnumerable<AuditLog>> GetByActionAsync(string action, int page = 1, int pageSize = 50);
}

public class AuditService(AppDbContext db) : IAuditService
{
    public async Task LogAsync(string action, string entityType, int entityId, string performedBy, string details)
    {
        db.AuditLogs.Add(new AuditLog { Action = action, EntityType = entityType, EntityId = entityId, PerformedBy = performedBy, Details = details });
        await db.SaveChangesAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetPagedAsync(int page, int pageSize) =>
        await db.AuditLogs.OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, int entityId) =>
        await db.AuditLogs.Where(a => a.EntityType == entityType && a.EntityId == entityId)
                .OrderByDescending(a => a.Timestamp).ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByActionAsync(string action, int page = 1, int pageSize = 50) =>
        await db.AuditLogs.Where(a => a.Action == action).OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
}
