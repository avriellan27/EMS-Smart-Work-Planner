using EMServices.Api.Services.Today;

namespace EMServices.Api.Services.Buddy;

public sealed class BuddyTask
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public required string Block { get; init; }
    public required TaskCategory Category { get; init; }
    public required DateOnly ScheduledDate { get; init; }
    public required string Owner { get; set; }
    public PlanTaskStatus Status { get; set; } = PlanTaskStatus.Open;
}

public sealed record BuddyRequest(int Id, int TaskId, string From, string To, string Note, DateTimeOffset ExpiresAt);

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
