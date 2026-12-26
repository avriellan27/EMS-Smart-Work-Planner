using EMServices.Api.Dtos.Today;
using EMServices.Api.Services.Today;

namespace EMServices.tests.Today;

public sealed class TodayPlanMapperTests
{
    [Fact]
    public void ToResponse_MapsCountsHoursTimesAndOverloadState()
    {
        var task = new PlanTask(
            1,
            "Water seepage follow-up",
            "Blk 208 #05-112",
            TaskCategory.ResidentUrgent,
            TaskPriority.High,
            new DateOnly(2026, 12, 17),
            new DateOnly(2026, 12, 18),
            2,
            PlanTaskStatus.Open);
        var overflowTask = new PlanTask(
            2,
            "Inspect roof drainage",
            "Blk 201 Rooftop",
            TaskCategory.Maintenance,
            TaskPriority.Medium,
            new DateOnly(2026, 12, 20),
            new DateOnly(2026, 12, 18),
            7,
            PlanTaskStatus.Open);
        var plan = new DailyPlan(
            new DateOnly(2026, 12, 18),
            [new PlannedTask(
                1,
                task,
                new TimeOnly(9, 0),
                new TimeOnly(11, 0),
                "Overdue by 1 day(s). Resident urgent: a resident is waiting, due 17 Dec.",
                true)],
            [overflowTask],
            new TimeOnly(12, 30),
            new TimeOnly(13, 30),
            2,
            0,
            8,
            true);

        var response = TodayPlanMapper.ToResponse(plan);

        Assert.Equal("2026-12-18", response.Date);
        Assert.Single(response.OverflowItems);
        Assert.Equal("12:30", response.LunchStart);
        Assert.Equal("13:30", response.LunchEnd);
        Assert.Equal(2, response.PlannedHours);
        Assert.Equal(0, response.FreeBufferHours);
        Assert.Equal(8, response.CapacityHours);
        Assert.True(response.IsOverloaded);

        var item = Assert.Single(response.Items);
        Assert.Equal(1, item.Rank);
        Assert.Equal(1, item.Id);
        Assert.Equal("ResidentUrgent", item.Category);
        Assert.Equal("High", item.Priority);
        Assert.Equal("09:00", item.Start);
        Assert.Equal("11:00", item.End);
        Assert.Equal(2, item.EffortHours);
        Assert.True(item.IsOverdue);
    }
}
