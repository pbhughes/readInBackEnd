namespace ReadInTracker.API.Models;

using System.ComponentModel.DataAnnotations;

public class Personnel
{
    public int Id { get; set; }
    [MaxLength(450)]
    public string? user_id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Rank { get; set; }
    public string ClearanceLevel { get; set; } = string.Empty;
    public string Organization { get; set; } = string.Empty;
    [MaxLength(450)]
    public string? EmailAddress { get; set; }
    public string? Phone { get; set; }
    public string? CountryCode { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public ICollection<ReadIn> ReadIns { get; set; } = [];
}
