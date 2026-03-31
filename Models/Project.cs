namespace ReadInTracker.API.Models;

public class Project
{
    public int    Id                  { get; set; }
    public string Name                { get; set; } = string.Empty;
    public string CodeWord            { get; set; } = string.Empty;
    public string ClassificationLevel { get; set; } = string.Empty;
    public string Description         { get; set; } = string.Empty;
    public DateTime CreatedAt         { get; set; } = DateTime.UtcNow;
    public bool IsActive              { get; set; } = true;
    public ICollection<ReadIn> ReadIns { get; set; } = [];
}
