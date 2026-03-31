using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Data;
using ReadInTracker.API.Models;

namespace ReadInTracker.API.Services;

public interface IChatService
{
    Task<IEnumerable<ChatMessageResponse>> GetByProjectAsync(int projectId);
    Task<ChatMessageResponse?> PostAsync(int projectId, ChatMessageDto dto);
    Task<bool> DeleteAsync(int projectId, int messageId);
}

public class ChatService(AppDbContext db, IAuditService audit) : IChatService
{
    public async Task<IEnumerable<ChatMessageResponse>> GetByProjectAsync(int projectId) =>
        await db.ChatMessages
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Include(m => m.Personnel)
            .OrderBy(m => m.SentAt)
            .Select(m => new ChatMessageResponse(m.Id, m.ProjectId, m.PersonnelId, m.Personnel.Name, m.Message, m.SentAt))
            .ToListAsync();

    public async Task<ChatMessageResponse?> PostAsync(int projectId, ChatMessageDto dto)
    {
        var isReadIn = await db.ReadIns.AnyAsync(r =>
            r.ProjectId == projectId &&
            r.PersonnelId == dto.PersonnelId &&
            r.ReadOutDate == null);

        if (!isReadIn) return null;

        var msg = new ChatMessage
        {
            ProjectId   = projectId,
            PersonnelId = dto.PersonnelId,
            Message     = dto.Message
        };
        db.ChatMessages.Add(msg);
        await db.SaveChangesAsync();

        await db.Entry(msg).Reference(m => m.Personnel).LoadAsync();
        await audit.LogAsync("CREATE", "ChatMessage", msg.Id, dto.PersonnelId.ToString(), $"Message in project {projectId}");

        return new ChatMessageResponse(msg.Id, msg.ProjectId, msg.PersonnelId, msg.Personnel.Name, msg.Message, msg.SentAt);
    }

    public async Task<bool> DeleteAsync(int projectId, int messageId)
    {
        var msg = await db.ChatMessages.FirstOrDefaultAsync(m => m.Id == messageId && m.ProjectId == projectId);
        if (msg is null) return false;
        db.ChatMessages.Remove(msg);
        await db.SaveChangesAsync();
        await audit.LogAsync("DELETE", "ChatMessage", messageId, "system", $"Deleted message from project {projectId}");
        return true;
    }
}
