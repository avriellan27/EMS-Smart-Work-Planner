namespace EMServices.Api.Dtos;

public sealed record OfficerBoardItemDto(
    string Name,
    string Initials,
    string CurrentFocus,
    string WorkStatus,
    string Duty,
    double LoadTodayHours,
    double CapacityHours = 8);
