using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Data;
using ReadInTracker.API.Models;

namespace ReadInTracker.API.Services;

public interface IReadInService
{
    Task<IEnumerable<ReadIn>> GetByProjectAsync(int projectId);
    Task<IEnumerable<ReadIn>> GetByPersonnelAsync(int personnelId);
    Task<ReadIn?> GetByIdAsync(int id);
    Task<ReadIn?> CreateAsync(ReadInDto dto);
    Task<bool>    ReadOutAsync(int id, string authorizedBy, string notes);
    Task<bool>    DeleteAsync(int id);
}

public class ReadInService(AppDbContext db, IAuditService audit) : IReadInService
{
    public async Task<IEnumerable<ReadIn>> GetByProjectAsync(int projectId) =>
        await db.ReadIns.AsNoTracking().Where(r => r.ProjectId == projectId)
                .Include(r => r.Personnel).Include(r => r.Project)
                .OrderByDescending(r => r.ReadInDate).ToListAsync();

    public async Task<IEnumerable<ReadIn>> GetByPersonnelAsync(int personnelId) =>
        await db.ReadIns.AsNoTracking().Where(r => r.PersonnelId == personnelId)
                .Include(r => r.Personnel).Include(r => r.Project)
                .OrderByDescending(r => r.ReadInDate).ToListAsync();

    public Task<ReadIn?> GetByIdAsync(int id) =>
        db.ReadIns.AsNoTracking().Include(r => r.Personnel).Include(r => r.Project)
          .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<ReadIn?> CreateAsync(ReadInDto dto)
    {
        var personExists = await db.Personnel.AnyAsync(p => p.Id == dto.PersonnelId && p.IsActive);
        var projectExists = await db.Projects.AnyAsync(p => p.Id == dto.ProjectId && p.IsActive);
        var alreadyIn = await db.ReadIns.AnyAsync(r => r.PersonnelId == dto.PersonnelId && r.ProjectId == dto.ProjectId && r.ReadOutDate == null);
        if (!personExists || !projectExists || alreadyIn) return null;

        var r = new ReadIn { PersonnelId = dto.PersonnelId, ProjectId = dto.ProjectId, AuthorizedBy = dto.AuthorizedBy, Notes = dto.Notes };
        db.ReadIns.Add(r);
        await db.SaveChangesAsync();
        await audit.LogAsync("READ_IN", "ReadIn", r.Id, dto.AuthorizedBy, $"Personnel {dto.PersonnelId} read in to Project {dto.ProjectId}");
        return r;
    }

    public async Task<bool> ReadOutAsync(int id, string authorizedBy, string notes)
    {
        var r = await db.ReadIns.FindAsync(id);
        if (r is null || r.ReadOutDate is not null) return false;
        r.ReadOutDate = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(notes)) r.Notes += $" | READ-OUT: {notes}";
        await db.SaveChangesAsync();
        await audit.LogAsync("READ_OUT", "ReadIn", id, authorizedBy, $"Personnel {r.PersonnelId} read out of Project {r.ProjectId}");
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var r = await db.ReadIns.FindAsync(id);
        if (r is null) return false;
        db.ReadIns.Remove(r);
        await db.SaveChangesAsync();
        return true;
    }
}
