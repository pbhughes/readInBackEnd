using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Data;
using ReadInTracker.API.Models;

namespace ReadInTracker.API.Services;

public interface IPersonnelService
{
    Task<IEnumerable<Personnel>> GetAllAsync();
    Task<Personnel?> GetByIdAsync(int id);
    Task<Personnel> CreateAsync(PersonnelDto dto);
    Task<Personnel?> UpdateAsync(int id, PersonnelDto dto);
    Task<bool> DeactivateAsync(int id);
}

public class PersonnelService(AppDbContext db, IAuditService audit) : IPersonnelService
{
    public async Task<IEnumerable<Personnel>> GetAllAsync() =>
        await db.Personnel.AsNoTracking().Where(p => p.IsActive)
                .Include(p => p.ReadIns).ThenInclude(r => r.Project)
                .ToListAsync();

    public Task<Personnel?> GetByIdAsync(int id) =>
        db.Personnel.AsNoTracking().Include(p => p.ReadIns).ThenInclude(r => r.Project)
          .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Personnel> CreateAsync(PersonnelDto dto)
    {
        var userId = dto.user_id?.StartsWith("auth0|") == true ? dto.user_id.Substring(6) : dto.user_id;

        // Check if user already exists (same email and user_id)
        var existing = await db.Personnel.FirstOrDefaultAsync(p => p.EmailAddress == dto.EmailAddress && p.user_id == userId);
        if (existing != null)
            return existing;

        var p = new Personnel { user_id = userId, Name = dto.Name, Rank = dto.Rank, ClearanceLevel = dto.ClearanceLevel, Organization = dto.Organization, EmailAddress = dto.EmailAddress, Phone = dto.Phone, CountryCode = dto.CountryCode };
        db.Personnel.Add(p);
        await db.SaveChangesAsync();
        await audit.LogAsync("CREATE", "Personnel", p.Id, "system", $"Created {p.Name}");
        return p;
    }

    public async Task<Personnel?> UpdateAsync(int id, PersonnelDto dto)
    {
        var p = await db.Personnel.FindAsync(id);
        if (p is null) return null;
        var userId = dto.user_id?.StartsWith("auth0|") == true ? dto.user_id.Substring(6) : dto.user_id;
        p.user_id = userId; p.Name = dto.Name; p.Rank = dto.Rank; p.ClearanceLevel = dto.ClearanceLevel; p.Organization = dto.Organization; p.EmailAddress = dto.EmailAddress; p.Phone = dto.Phone; p.CountryCode = dto.CountryCode;
        await db.SaveChangesAsync();
        await audit.LogAsync("UPDATE", "Personnel", id, "system", $"Updated {p.Name}");
        return p;
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var p = await db.Personnel.FindAsync(id);
        if (p is null) return false;
        p.IsActive = false;
        await db.SaveChangesAsync();
        await audit.LogAsync("DEACTIVATE", "Personnel", id, "system", $"Deactivated {p.Name}");
        return true;
    }
}
