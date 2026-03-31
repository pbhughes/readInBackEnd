using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Data;
using ReadInTracker.API.Models;

namespace ReadInTracker.API.Services;

public interface IProjectService
{
    Task<IEnumerable<Project>> GetAllAsync();
    Task<Project?> GetByIdAsync(int id);
    Task<Project>  CreateAsync(ProjectDto dto);
    Task<Project?> UpdateAsync(int id, ProjectDto dto);
    Task<bool>     DeactivateAsync(int id);
}

public class ProjectService(AppDbContext db, IAuditService audit) : IProjectService
{
    public async Task<IEnumerable<Project>> GetAllAsync() =>
        await db.Projects.AsNoTracking().Where(p => p.IsActive)
                .Include(p => p.ReadIns).ThenInclude(r => r.Personnel)
                .ToListAsync();

    public Task<Project?> GetByIdAsync(int id) =>
        db.Projects.AsNoTracking().Include(p => p.ReadIns).ThenInclude(r => r.Personnel)
          .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Project> CreateAsync(ProjectDto dto)
    {
        var p = new Project { Name = dto.Name, CodeWord = dto.CodeWord, ClassificationLevel = dto.ClassificationLevel, Description = dto.Description };
        db.Projects.Add(p);
        await db.SaveChangesAsync();
        await audit.LogAsync("CREATE", "Project", p.Id, "system", $"Created {p.CodeWord}");
        return p;
    }

    public async Task<Project?> UpdateAsync(int id, ProjectDto dto)
    {
        var p = await db.Projects.FindAsync(id);
        if (p is null) return null;
        p.Name = dto.Name; p.CodeWord = dto.CodeWord; p.ClassificationLevel = dto.ClassificationLevel; p.Description = dto.Description;
        await db.SaveChangesAsync();
        await audit.LogAsync("UPDATE", "Project", id, "system", $"Updated {p.CodeWord}");
        return p;
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var p = await db.Projects.FindAsync(id);
        if (p is null) return false;
        p.IsActive = false;
        await db.SaveChangesAsync();
        await audit.LogAsync("DEACTIVATE", "Project", id, "system", $"Deactivated {p.CodeWord}");
        return true;
    }
}
