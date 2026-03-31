namespace ReadInTracker.API.Models;

public class ReadIn
{
    public int       Id           { get; set; }
    public int       PersonnelId  { get; set; }
    public int       ProjectId    { get; set; }
    public DateTime  ReadInDate   { get; set; } = DateTime.UtcNow;
    public DateTime? ReadOutDate  { get; set; }
    public string    AuthorizedBy { get; set; } = string.Empty;
    public string    Notes        { get; set; } = string.Empty;
    public Personnel Personnel    { get; set; } = null!;
    public Project   Project      { get; set; } = null!;
}
