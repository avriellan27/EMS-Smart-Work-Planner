# Ranked Daily Plan

## 1. Goal

Produce a ranked daily run sheet for one estate officer. Rank categories in this order: Safety first, then Resident Urgent, then Maintenance. Every task shown in the plan must include a visible reason explaining its category and, when applicable, its overdue status.

This work belongs to the existing `EMServices.api` ASP.NET Core Web API project and `EMServices.web` Razor Pages project. The existing API controller namespace is `EMServices.Api.Controllers`; the Today page namespace is `EMServices.Web.Pages.Today`.

## 2. Ranking rules

1. Exclude tasks whose status is `Completed` or `PendingTakeover`.
2. Include a task only when its `ScheduledDate` is today or earlier. A date earlier than today means the task is carried over.
3. Sort included tasks by:
   1. Category: Safety, Resident Urgent, Maintenance.
   2. Earliest `DueDate` first.
   3. Priority: High, Medium, Low.
   4. `Id` ascending as the deterministic final tie-breaker.
4. Assign ranks in the resulting order, starting at 1.

## 3. Reason text

Use these exact base reason strings:

- Safety: `Safety first: safety work always ranks above other tasks.`
- Resident Urgent: `Resident urgent: a resident is waiting, due {d MMM}.`
- Maintenance: `Maintenance: planned work, due {d MMM}.`

Format `{d MMM}` as the due date's day number and abbreviated month (for example, `7 Jun`). If `DueDate` is before today, prepend `Overdue by {n} day(s). ` to the base reason, where `n` is the number of calendar days between today and `DueDate`. The prefix is followed by one space before the base reason.

## 4. Scheduling rules

- The working day is 09:00–18:00. Lunch is 12:30–13:30, leaving a daily capacity of 8 hours.
- Process tasks in rank order and place them back to back, starting at 09:00.
- If a task's proposed time interval overlaps lunch, move that task's start to 13:30. Continue subsequent tasks back to back from the resulting end time; do not reorder tasks to fill gaps.
- If a task cannot finish by 18:00, put it and all lower-ranked tasks that follow it in the `Overflow` list. Do not schedule a lower-ranked task ahead of an overflowed task to use the remaining time.
- `PlannedHours` is the sum of scheduled task hours only.
- `FreeBufferHours` is `max(0, capacityHours - sum of the hours of all included tasks)`, including overflow tasks.
- `IsOverloaded` is true when the sum of all included task hours is greater than 8; exactly 8 hours is not overloaded.

## 5. Data model

Define a plain input record named `PlanTask` for the planning engine only, with these fields: `Id`, `Title`, `Block`, `Category`, `Priority`, `DueDate`, `ScheduledDate`, `EffortHours`, and `Status`. Keep this input independent of Avriel's task entity; the engine must not depend on that entity.

## 6. Endpoint

Implement `GET api/plan/today` in the existing API project. The workspace currently has `PlanController` in `EMServices.Api.Controllers` with the `api/plan` route and a `today` action; replace its placeholder response with the ranked daily plan.

Return the plan date, scheduled items with rank, start, end, reason, and `isOverdue`, overflow items, lunch start/end times, `plannedHours`, `freeBufferHours`, `capacityHours`, and `isOverloaded`.

## 7. Page

Use the existing Razor Pages Today page at `EMServices.web/Pages/Today` (page model namespace `EMServices.Web.Pages.Today`) to show the run sheet. The page must include scheduled tasks, a lunch row, free-time buffer, an overload banner when applicable, and an empty state when there are no scheduled tasks.

## 8. Tests (xUnit)

Cover at least:

- Category order.
- Due-date tie-break.
- Priority tie-break.
- Empty input list.
- Exactly 8 hours is not overloaded.
- More than 8 hours is overloaded.
- A task overlapping lunch moves to 13:30.
- Overflow never contains a Safety task while a Maintenance task is scheduled.
- `Completed` and `PendingTakeover` statuses are excluded.
- Overdue reason text, including the overdue prefix and exact base reason.

## 9. Out of scope for now

Move Up/Down, Accept Plan, Regenerate Plan, login, and database integration.

## 10. Open questions

- Confirm task field names with Avriel.
- Confirm who sets `ScheduledDate` with Jiayi.
