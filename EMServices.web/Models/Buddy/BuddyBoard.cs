namespace EMServices.Web.Models.Buddy;

public sealed record BuddyTaskDto(int Id, string Title, string Block, string Category);

public sealed record BuddyRequestDto(
    int Id, string Title, string Block, string From, string To, string Note, int SecondsLeft);

public sealed record HistoryDto(DateTimeOffset At, string Task, string From, string To, string Result);

public sealed record BuddyBoard(
    string Me,
    string? Buddy,
    IReadOnlyList<BuddyTaskDto> MyTasks,
    IReadOnlyList<BuddyTaskDto> BuddyToday,
    int BuddyTotal,
    IReadOnlyList<BuddyRequestDto> Incoming,
    IReadOnlyList<BuddyRequestDto> Outgoing,
    IReadOnlyList<HistoryDto> History);
