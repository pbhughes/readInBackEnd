namespace ReadInTracker.API.Models;

public record PersonnelDto(string Name, string? Rank, string ClearanceLevel, string Organization, string? EmailAddress, string? Phone, string? CountryCode, string? user_id = null);
public record ProjectDto(string Name, string CodeWord, string ClassificationLevel, string Description);
public record ReadInDto(int PersonnelId, int ProjectId, string AuthorizedBy, string Notes);
public record ReadOutDto(string AuthorizedBy, string Notes);
public record ChatMessageDto(int PersonnelId, string Message);
public record ChatMessageResponse(int Id, int ProjectId, int PersonnelId, string PersonnelName, string Message, DateTime SentAt);
