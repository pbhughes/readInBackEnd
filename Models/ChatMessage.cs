namespace ReadInTracker.API.Models;

public class ChatMessage
{
    public int       Id          { get; set; }
    public int       ProjectId   { get; set; }
    public int       PersonnelId { get; set; }
    public string    Message     { get; set; } = string.Empty;
    public DateTime  SentAt      { get; set; } = DateTime.UtcNow;
    public Project   Project     { get; set; } = null!;
    public Personnel Personnel   { get; set; } = null!;
}
