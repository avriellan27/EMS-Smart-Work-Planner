# Ops Centre

## Goal

Build the Ops Centre page so estate officers and supervisors can review new alerts raised by the Operations Centre, convert an alert into a task, dismiss it (and undo a dismissal), and see the work currently in progress across officers. The existing Ops Centre menu entry and placeholder page are already present. This plan covers the page and the API/service contract; it does not assume a database, task-management backend, real authentication, or user/leave model that is not in the repository.

## Existing conventions and findings

- The API uses `EMServices.Api.Controllers`, `EMServices.Api.Dtos.*`, and `EMServices.Api.Services.*`. `PlanController` uses a primary constructor, returns typed `ActionResult<T>`, and receives services through DI. API service registrations are in `EMServices.api/Program.cs`.
- API DTOs are records with a mapper in the DTO file (`TodayPlanResponse` / `TodayPlanMapper`). The only existing task-shaped type is `EMServices.Api.Services.Today.PlanTask`, a planning input record; `ITodaySampleTaskSource` is a stub. There is no persisted task entity, task service, repository, or database setup in the API.
- In `PlanTask`, `ScheduledDate` is the date used to decide whether work is planned for today (the Today builder includes dates on or before today); `PlanTaskStatus.InProgress` marks work in progress. The projection has no officer/assignee field, so it cannot by itself power a per-officer board or create a real task.
- No API or web user entity was found. The web's `ICurrentUserService` exposes `Name`, `Role`, and `BuddyName`, but its registered `StubCurrentUserService` only supplies the sample name and the role string `Estate Officer`; it does not supply Officer/Supervisor identities or authenticated claims. The API has authorization middleware but no authentication configuration.
- There is no Activity Log entity, writer/service, or persistence; the Activity Log page is a placeholder. There is also no field or service indicating that an officer is on leave.
- The web uses Razor Pages under `EMServices.Web.Pages.*`, page models with constructor injection, and typed `HttpClient` services registered in `EMServices.web/Program.cs`. `TodayApiClient` demonstrates the API-call pattern, though its broad catch-and-null behavior should not be copied for Ops Centre mutations; surface API failures to the page.
- The shared layout already injects `ICurrentUserService`, loads `wwwroot/css/theme.css`, `_ToastContainer`, and `wwwroot/js/toast.js`. `window.showToast(message, type)` supports success, warning, and error messages. The theme defines `--em-*` colors and `.em-card` / `.btn-em-*` styles. The Ops Centre route is already in `Navigation/NavMenu.cs`, so no navigation edit is needed.

## Data model

Add an `OpsAlert` entity with these fields, preserving the requested field names:

| Field | Meaning |
|---|---|
| `Id` | Alert identifier. |
| `Title` | Alert title; used in duplicate detection. |
| `Block` | Affected block/location; used in duplicate detection and board visibility. |
| `Level` | Source-provided alert level, retained distinctly from `Priority`. |
| `Priority` | `Critical`, `High`, `Medium`, or `Low`. |
| `IsSafety` | Whether the alert is safety-related. |
| `RaisedBy` | Name of the Operations Centre staff member who raised it (sample values include Wei Ling and Hafiz until a real user model exists). |
| `RaisedAt` | Time the alert was raised. |
| `Status` | `New`, `Converted`, or `Dismissed`. |
| `TaskId` | Nullable identifier for the task created from this alert. |
| `DismissedAt` | Nullable time of dismissal; clear it when undoing dismissal. |

Keep OpsAlert records in an in-memory store behind `IOpsAlertStore`; this is intentionally temporary and does not add or assume a database. Initialize the sample store with six alerts, including two Safety alerts and mixed priorities, attributed to the sample Operations Centre staff. The Today board must read task data from the existing Today feature's task source and `PlanTask`, not maintain a second sample task list. In this repository the current interface is named `ITodaySampleTaskSource` (the requested `ITodayTaskSource` name is not present); consume the existing source as-is and do not edit Today code. Use `PlanTask.ScheduledDate` and the existing Today inclusion rule (`ScheduledDate <= today`) to calculate an officer's planned hours for today, and use the highest-priority `InProgress` PlanTask for `CurrentFocus`, falling back to `No active task`.

`PlanTask` does not contain an officer/assignee identity, and the Today stub has no task-creation operation. Thus the Today stub can provide the source task values, but cannot identify real officer names/ownership or create and retain converted tasks. Use a small sample officer/assignment mapping and task-creation implementation until the group adds the real task and officer foundation; do not duplicate the Today sample task list or change Today code. Likewise, the current code has no leave status, authenticated identity/role source, or Activity Log writer. Use small sample implementations for on-leave status, authentication/role context, and Activity Log writes until the group adds each real foundation. Keep these sample seams behind service interfaces so they can be replaced without changing the Ops Centre contract. In-memory alert state and sample side effects are not durable and must be clearly identified as temporary.

## API, DTOs, and service

Add an Ops Centre controller, typed request/response DTOs, and an injected service. The service owns ordering, duplicate detection, state transitions, task mapping, authorization decisions, board assembly, and Activity Log calls; the controller validates request shape and returns explicit results. Use the repository's typed DTO/mapper pattern. Proposed routes:

| Method and route | Contract |
|---|---|
| `GET /api/ops-centre/alerts?skip=0&take=20` | Return all `New` alerts first, ordered Safety first (`IsSafety`), then priority `Critical`, `High`, `Medium`, `Low`, then newest `RaisedAt`; follow them with `Converted` alerts whose `RaisedAt` is within the last 24 hours, using the same ordering. Exclude dismissed and older converted alerts. Apply nonnegative `skip` and a bounded positive `take` after ordering. Include paging information (for example, `HasMore`) for “View older alerts”. Include a duplicate-warning flag without suppressing any alert. |
| `POST /api/ops-centre/alerts/{id}/convert` | Accept a conversion request with an optional target officer identifier for supervisors. Return the updated alert and created task reference/details so the page can show “Open task”. A repeated conversion must not create another task. |
| `POST /api/ops-centre/alerts/{id}/dismiss` | Change a `New` alert to `Dismissed`, set `DismissedAt`, and record the successful action in the Activity Log. |
| `POST /api/ops-centre/alerts/{id}/undo-dismiss` | Change a `Dismissed` alert back to `New`, clear `DismissedAt`, and return it to the new-alert list. Do not undo a converted alert. |
| `GET /api/ops-centre/officer-board` | Return each visible officer and their task(s) currently marked `InProgress`, with officer, block, task title, and status fields needed by the board. The existing task projection has no assignee; this requires the real task/user source. |
| `POST /api/ops-centre/demo-alert` | Create and return one clearly marked demo alert using the same entity/service path. Gate this development/demo operation so it cannot be used in production. |

Suggested DTOs: `OpsAlertDto` (all alert fields needed by the page plus duplicate flag and linked task summary), `OpsAlertListResponse` (items, skip/take, `HasMore`), `ConvertOpsAlertRequest` (optional officer ID), `OpsAlertActionResponse`, and `OfficerBoardResponse` / `OfficerBoardItemDto`. Define enum serialization consistently with the existing API's string DTO fields. Reject invalid IDs, paging values, state transitions, and unauthorized target assignments with appropriate client/conflict responses; do not silently return a success-shaped fallback.

The `Critical` alert priority has no direct value in the existing planning `TaskPriority` enum (`High`, `Medium`, `Low`). On task creation map alert categories as follows: `IsSafety` => `Safety`; otherwise `Critical` or `High` => `ResidentUrgent`; otherwise `Medium` or `Low` => `Maintenance` (never `Long-term`). Map alert `Critical` to task priority `High`, since the current task priority set has no `Critical` value. The real task creation API/model must confirm this mapping before implementation.

The service must record successful conversion and dismissal in the Activity Log, including actor, alert, action, and created task where applicable. Until the group adds the real Activity Log foundation, use a small sample Activity Log implementation behind an interface. Likewise, use the small sample task-creation implementation until a real task service exists; keep alert records in the in-memory `IOpsAlertStore`, and make each conversion update alert state only after sample task creation and logging succeed. These temporary implementations are not durable and must not be presented as production persistence.

## Business rules

- `New` alerts appear first in the feed, sorted Safety first, then `Critical` to `Low`, then newest first. Follow them with `Converted` alerts whose `RaisedAt` is within the last 24 hours, sorted the same way; exclude dismissed and older converted alerts. Use the existing `RaisedAt` field for this retention window (do not add a converted-at column), and paginate after sorting so older-alert pages preserve the same ordering.
- A title-and-block match raised within the preceding 24 hours is flagged as a possible duplicate, not removed, merged, or blocked. The exact title/block normalization (case and whitespace) should follow the eventual data-source convention; make the duplicate window deterministic and test its boundary.
- A new alert can create at most one task. Enforce this in the service and in-memory store transition, including concurrent convert attempts. A `Converted` alert is represented by an “Open task” link/button using its `TaskId`, not another Convert action.
- Officers always convert to themselves; the server derives the actor and does not trust a client-supplied officer ID. Supervisors can select the target officer and see all blocks. Until the real identity/role foundation exists, use the small sample authentication/role implementation described in the data section; preserve the supervisor-wide-block rule.
- Before assigning to an officer on leave, warn and require explicit confirmation. Until the group adds an authoritative leave field/service, use the small sample leave-status implementation described in the data section; do not invent a production officer field.
- Convert and dismiss write Activity Log events only after their state change succeeds. Coordinate sample task creation, alert conversion, and sample Activity Log writes so the alert never says Converted without its linked task. Undo dismissal restores the alert; it does not create a log entry unless the eventual Activity Log convention requires one.
- Only supervisors can select another assignee or access all blocks. Use the temporary sample authentication/role implementation until the group adds the real authenticated server-side user/role context.

## Page design

Use the existing `/OpsCentre` Razor Page and existing shared header, cards, theme variables, and toast container. Lay out two clearly labelled sections:

1. **Alert feed**: alert cards show title, block, level, priority, Safety indicator, raiser, and raised time. New alerts appear first with Convert and Dismiss actions; recent converted alerts appear below them for up to 24 hours from `RaisedAt`, with a Converted badge and “Open task” action. Show a possible-duplicate warning on every matching alert without hiding it. Add “View older alerts” using `skip`/`take`, preserving the feed's sort order.
2. **Officer board**: group current in-progress work by officer and show block, task, and in-progress state. Supervisors see all blocks. Officer scope must follow the real access model once identified.
3. **Demo alert**: provide a clearly labelled development/demo action only where it can be safely gated.

Render distinct loading, empty, and error states: an initial loading indicator for asynchronous refresh, a friendly all-clear message when there are no new alerts, a separate no-current-work message for an empty board, and a recoverable error with Retry when loading fails. Show conversion/dismissal success or failure with the shared toast mechanism; dismissal feedback must expose an Undo action in the page response (the current generic toast API only accepts text and cannot contain an action button). Require confirmation for a leave warning before posting the assignment. Use POST handlers and antiforgery protection for mutations; keep API errors visible instead of silently swallowing them.

Accessibility: semantic headings and sections, a labelled alert list and officer board, visible text as well as color for Safety/priority, keyboard-operable controls and supervisor selector, associated labels/help text, focus retained or moved sensibly after mutations, and polite live announcements for refreshed lists/toasts (assertive announcement for blocking errors). Respect the existing reduced-motion theme rule and maintain responsive card layout.

## Files for implementation

### Existing files to edit (minimum)

| File | Why |
|---|---|
| `EMServices.api/Program.cs` | Register the alert service/store and the small sample task, leave, authentication, and Activity Log implementations in the existing explicit startup. |
| `EMServices.web/Program.cs` | Register the Ops Centre typed API client/service using the existing `HttpClient` pattern. |
| `EMServices.web/Pages/OpsCentre/Index.cshtml` | Replace the current placeholder with the alert feed, board, states, and actions. |
| `EMServices.web/Pages/OpsCentre/Index.cshtml.cs` | Load API data and handle conversion, dismissal, undo, paging, and demo POSTs using the current page-model convention. |

### New files

- `EMServices.api/Models/Entities/OpsAlert.cs` — alert entity and its status/priority values.
- `EMServices.api/Dtos/OpsCentre/OpsCentreDtos.cs` — API request/response DTOs and mapping.
- `EMServices.api/Controllers/OpsCentreController.cs` — Ops Centre routes and HTTP response handling.
- `EMServices.api/Services/OpsCentre/IOpsCentreService.cs` and `OpsCentreService.cs` — alert/task/board use cases and business rules.
- `EMServices.web/Models/OpsCentre/OpsCentreDtos.cs` — web-side API response/request models, following `Models/Today`.
- `EMServices.web/Services/OpsCentre/OpsCentreApiClient.cs` — typed HTTP client, following `TodayApiClient` but surfacing failures for page handling.
- `EMServices.web/Pages/OpsCentre/Index.cshtml.css` — page-specific styles, keeping feature CSS out of the shared theme.

No edit is currently needed to `Navigation/NavMenu.cs` (Ops Centre is already linked), `Pages/Shared/_Layout.cshtml` (theme and toast support are already loaded), or `wwwroot/css/theme.css` (shared tokens and cards already exist). The alert store and the task, leave, authentication, and Activity Log adapters are temporary in-memory/sample implementations; do not add database setup or change any Today code as part of this plan.

## Service test cases

- [ ] List includes all `New` alerts and `Converted` alerts with `RaisedAt` within the last 24 hours, excludes dismissed and older converted alerts, and places converted alerts below all new alerts.
- [ ] Within each status group, feed ordering puts Safety before non-Safety, then Critical/High/Medium/Low, then newest `RaisedAt` first; ties remain deterministic.
- [ ] `skip`/`take` returns the correct window after sorting, validates invalid values, and reports whether another page exists.
- [ ] Same title and block raised within 24 hours are flagged as possible duplicates; both alert records remain available. Test just inside, exactly at, and outside the 24-hour boundary using a controlled clock.
- [ ] Converting a Safety alert creates a Safety task; non-safety Critical/High creates Resident Urgent; Medium/Low creates Maintenance and never Long-term; Critical maps to task priority High.
- [ ] Officer conversion targets the acting officer regardless of a supplied target ID; supervisor may choose an allowed officer. Unauthorized role/target attempts fail.
- [ ] A leave-status assignment returns the required warning and does not assign until explicitly confirmed. This test depends on Avriel identifying the existing leave field/source.
- [ ] Successful conversion stores the task link and Converted status and writes one Activity Log entry; a repeated or concurrent conversion creates no second task and returns a conflict/state error.
- [ ] Successful dismissal sets status and timestamp and writes one Activity Log entry; repeated invalid dismissal does not report success.
- [ ] Undo dismissal changes status to New and clears `DismissedAt`; undo of a converted or non-dismissed alert fails without changing state.
- [ ] Officer board includes only tasks with `InProgress`, groups them by officer/block according to the access scope, and excludes non-in-progress tasks; scheduled-today logic uses `ScheduledDate`.
- [ ] Demo generation creates a valid, distinct New alert through the normal service path and is rejected outside the permitted development/demo environment.
- [ ] Task creation or Activity Log persistence failure does not leave an alert in a partial Converted state.
