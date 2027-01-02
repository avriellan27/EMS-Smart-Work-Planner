# Insights

## Goal

Show how work is going over an inclusive date range, with a summary, category breakdown, officer workload, actionable suggestions, and CSV export. Officers see only their own records. Supervisors see team insights and can select **All officers** or one officer; the team workload table flags every officer at **2,800 units or more**.

This plan covers the Insights API and the existing Razor Page. It adds no database table or column. Task and workload data are explicitly sample data until the group provides a persisted task model with ownership and units.

## Existing conventions and findings

- The API uses `EMServices.Api.Controllers`, `EMServices.Api.Dtos.*`, and `EMServices.Api.Services.*`, with services registered explicitly in `EMServices.api/Program.cs`. The existing API has no authentication setup or authenticated controller context; `UseAuthorization()` alone does not authenticate requests.
- `EmsDbContext` currently contains Accounts, ActivityLog, and OpsAlerts. `OpsAlert` is already persisted for Ops Centre; it is unrelated to Insights and must not be changed for this feature. `AccountService` provides account names and roles (`All()`, `OfficerNames()`, `FindByName()`), and writes to the existing ActivityLog via `Log()`.
- There is no persisted task entity, task repository, or task service. The existing planning record is `EMServices.Api.Services.Today.PlanTask`; it has title, block, category, priority, due/scheduled dates, effort hours, and status, but no officer/assignee or workload-units field. Its categories are exactly `Safety`, `ResidentUrgent`, and `Maintenance`; there is no `Long-term` category. Display `ResidentUrgent` as **Resident Urgent**.
- The existing source is named `ITodaySampleTaskSource` (not `ITodayTaskSource`) and returns sample `PlanTask` records for one date. Use it through an Insights adapter where useful, but do not edit Today code. Today sample data is not historical, assigned, or measured in units.
- Web sign-in and role policies exist. `/Insights` is already linked in `Navigation/NavMenu.cs` and restricted to Staff (Officer or Supervisor). `CurrentUserService` reads the account set by cookie validation and exposes its `Account`, `Name`, and display `Role`. However, `EMServices.web/Program.cs` currently registers both the real `CurrentUserService` and `StubCurrentUserService` for `ICurrentUserService`; ensure the real service is the one resolved for Insights and use the canonical account role, not the display label, for role checks.
- The existing Insights Razor Page is a placeholder. The shared theme already defines `--em-red: #C8102E`, cards, buttons, category badges, phone breakpoints, and reduced-motion behavior. Follow the Razor Page and typed `HttpClient` conventions; do not copy `TodayApiClient`'s catch-and-return-null behavior for failures.

## Scope and data

Add API contracts and sample implementations behind interfaces; do not introduce a new database model, DbSet, migration, table, or column.

- Define `IInsightsDataSource` to provide task/workload facts for a requested inclusive date range and optional officer ID. Its sample implementation may read task labels, categories, dates, status, priority, and hours from `ITodaySampleTaskSource` / `PlanTask`, then join them to clearly labelled sample officer assignments and sample unit values. It must not convert effort hours into units or claim these mappings are real. Because the Today source only supplies a current sample set and has no owner or units, use a separate explicit sample projection/history where needed for date-range and workload demonstrations; identify all such values as sample.
- Define an Insights task projection with task ID, scheduled/work date, category, officer name, units, `IsCompleted`, and nullable `CompletionDate`. Sample history includes completed and incomplete tasks, including a task whose completion date is outside the report window. Task membership uses the work date within the inclusive range; completed count/units include only `IsCompleted` tasks whose completion date is also within that inclusive range. Return all three category buckets, including zero-valued ones; never add or emit Long-term.
- Use `AccountService` to obtain the officer list and canonical roles/names, rather than duplicating account names in Insights. Exclude Supervisors and Admins from officer workload rows. Until the task model has ownership, the assignment join is sample-only.
- Define `IInsightsSuggestionStore` and an in-memory implementation for enabled/disabled toggle state. Keep it behind the interface and singleton-scoped for the running API process. The sample suggestion generator and its rules are also temporary; clearly label suggestions as sample/advisory until approved operational rules exist. Unknown or out-of-scope suggestion IDs must not be treated as a successful toggle.
- Replace the sample data adapter when the shared task foundation provides persisted tasks with officer ownership, category, relevant date, and a defined units measure. Replace the in-memory suggestion store only if toggle state must survive API restarts, be shared across API instances, or be retained as a user preference. No Insights table is needed for the MVP; a persistence table becomes justified only for that durability/shared-state requirement. If toggles later mean accepting or completing work, use the task/workflow feature rather than persisting a duplicate Insights task state.

## Query and access rules

All GET endpoints accept `from` and `to` as ISO `yyyy-MM-dd` dates, inclusive, in the app's Singapore-local business date, plus optional `officerId` (account ID). If omitted, default to the most recent 30 calendar days through today and the user's allowed scope. Validate `from <= to`; malformed dates or a reversed range are `400 Bad Request`. A supplied officer ID must identify an account whose canonical role is Officer; invalid, unknown, or non-officer IDs are `400 Bad Request`.

At the web layer, derive the signed-in user's account ID and role from `CurrentUserService` / its request account. For Officers, force `officerId` to their own ID for every page load, refresh, export, and toggle request; ignore any officer ID supplied by the browser. Supervisors may request no officer ID (All officers) or one valid officer ID. The selector is only rendered for Supervisors. Enforce those rules in Razor Page handlers, not only in JavaScript.

**Known limitation:** The API itself has no authentication. A caller who reaches the API directly can omit or change `officerId` and request other officers' data; the web-layer filter does not secure direct API calls. Treat API endpoints as trusted-network/demo endpoints until server-side API authentication and authorization are added. Do not imply that the API currently enforces officer-only access.

## API and response contracts

Use `ProblemDetails` (or the API's consistent typed error response) with an actionable `detail` for errors. API data-source failures should surface as service errors (for example `503 Service Unavailable`), not empty successful reports. Each endpoint applies the same date and officer validation above; endpoints without meaningful parameters ignore neither access scope nor errors.

| Method and route | Query parameters | Successful response | Error cases |
|---|---|---|---|
| `GET /api/insights/summary` | `from`, `to`, optional `officerId` | `200` JSON `{ from, to, officerId, officerName, totalUnits, taskCount, completedTaskCount, completedUnits, completionRate, categories: [{ category, units, taskCount }], dailyTotals: [{ date, units }] }`. Completion rate is completed task count / task count, as a percentage rounded to two decimals; it is zero when there are no tasks. Completed count and units require both task work date and completion date to be in range. | `400` invalid date range/officer; `503` data source unavailable. |
| `GET /api/insights/categories` | `from`, `to`, optional `officerId` | `200` JSON `{ from, to, officerId, categories: [{ category, units, taskCount, completedTaskCount, completedUnits, completionRate, sharePercent }] }`, always exactly Safety, Resident Urgent, Maintenance in the response, with zeroes for absent categories. `completionRate` is completed units / category units, zero when category units are zero; `sharePercent` uses all report units as its denominator. | `400` invalid date range/officer; `503` data source unavailable. |
| `GET /api/insights/workload` | `from`, `to`, optional `officerId` | `200` JSON `{ from, to, thresholdUnits: 2800, officers: [{ officerId, officerName, units, taskCount, completedTaskCount, completionRate, isFlagged }] }`. Completion rate is completed task count / task count, or zero for no tasks. With no officer filter, return every Officer account including officers with zero units; with an officer filter, return only that officer. `isFlagged` is true when `units >= 2800` (exactly 2,800 is flagged). | `400` invalid date range/officer; `503` account/data source unavailable. |
| `GET /api/insights/suggestions` | `from`, `to`, optional `officerId` | `200` JSON `{ from, to, officerId, items: [{ id, title, detail, isEnabled, category? }] }`. IDs are generated by the sample suggestion provider and refer to the current suggestion scope; suggestions are advisory and marked sample until their rules are approved. | `400` invalid date range/officer; `503` data source unavailable. |
| `POST /api/insights/suggestions/{id}/toggle` | `from`, `to`, optional `officerId` | `200` JSON `{ id, isEnabled }` with the new state from `IInsightsSuggestionStore`. Validate that the ID is a suggestion in the requested scope before changing state. | `400` invalid date range/officer; `404` unknown or out-of-scope suggestion ID; `503` store/data source unavailable. |
| `GET /api/insights/export` (CSV) | `from`, `to`, optional `officerId` | `200 text/csv` attachment. Header row: `date,officerId,officerName,category,taskCount,units,completedTaskCount,completedUnits,completionRate`; subsequent rows use the same filters and completion-date rule. CSV totals reconcile to summary, category, and workload totals for the same filters. An empty result still returns the header. | `400` invalid date range/officer; `503` data source unavailable. |

Use stable category wire values matching `PlanTask` (`Safety`, `ResidentUrgent`, `Maintenance`) and friendly display labels in the web UI. CSV content and report values must use the identical date/officer scope and category rules as JSON responses.

## Business rules

- Officer-only scope is applied on every web request, including `GET` refreshes, CSV download, and suggestion toggle POSTs. A browser-supplied officer filter never widens an Officer's scope.
- Supervisors can view all officers or one officer and see the selected scope reflected in headings, filters, and export. The workload table's threshold is inclusive: `units >= 2800` flags the row; lower values do not.
- Category totals include only Safety, Resident Urgent, and Maintenance. Do not create, map to, or display Long-term. Use the existing `PlanTask.Category` where applicable.
- Define the sample unit aggregation/date basis consistently in the DTO and UI. Do not present `EffortHours` as units. Task count and total units are based on the task work date; completed count/units additionally require `IsCompleted` and a completion date within the same inclusive range. Summary/workload completion rate uses completed tasks / tasks; category completion rate uses completed units / category units; both are zero when their denominator is zero. These completion fields currently come only from the sample source. Once the real task source exists, confirm the authoritative task date and units formula with the team before swapping the adapter.
- Suggestion toggles change only in-memory state, are validated against the visible suggestion set, and may reset on process restart. Do not report success when the suggestion store fails.

## Web page plan

Use the existing route and placeholder files, plus feature-specific assets. Suggested implementation files:

| File | Purpose |
|---|---|
| `EMServices.web/Pages/Insights/Index.cshtml` | Page sections, date controls, supervisor-only officer selector, accessible empty/error/loading states, report content, CSV link, suggestion actions. |
| `EMServices.web/Pages/Insights/Index.cshtml.cs` | Load report data; apply the forced Officer scope or validated Supervisor scope; handle refresh/export and antiforgery-protected toggle POSTs; surface API errors. |
| `EMServices.web/Models/Insights/InsightsModels.cs` | Web response models for summary, categories, workload, and suggestions. |
| `EMServices.web/Services/InsightsApiClient.cs` | Typed client for the Insights endpoints; preserve status/details and throw/report failures explicitly. |
| `EMServices.web/wwwroot/css/insights.css` | Feature layout and visuals using existing theme tokens. |
| `EMServices.web/wwwroot/js/insights.js` | Optional progressive enhancement for filter submission, loading announcements, and accessible toggle feedback; server-side scope remains authoritative. |
| `EMServices.api/Controllers/InsightsController.cs`, `Dtos/Insights/InsightsDtos.cs`, `Services/Insights/*` | API endpoints, response/error contracts, aggregation service, `IInsightsDataSource` sample adapter, and `IInsightsSuggestionStore` in-memory implementation. |

Keep the theme red and white, use primary `#C8102E` / `--em-red`, white cards and existing muted/border tokens. Include:

1. A page heading with selected date range and officer/team context.
2. Date range controls and a supervisor-only Officer selector with **All officers** and each Officer; use labelled native inputs/select and a submit/apply control.
3. Summary KPI cards for total units, tasks in period, tasks completed, completion rate, and completed units, followed by the category chart and legend. The legend includes each category's units, task count, completed task count, completed units, completion rate, and share (with an accessible text/table alternative).
4. Supervisor workload table with officer name, units, task count, completed count, completion rate, and a visible text/badge such as **At or above 2,800 units**. Never use color alone for this warning. Officer view contains only their own workload summary.
5. Suggestions list with explanatory text and an accessible enabled/disabled control. Confirm the meaning of toggle with the feature owner; do not imply it creates or completes tasks.
6. CSV export link/button preserving the current filters.

Provide distinct initial loading, no-data, empty-category, and recoverable error states with Retry. A no-data result shows zero-valued categories and a friendly message; it is not an API failure. Announce refreshed results and toggle outcomes with a polite live region; use an alert for blocking errors. Preserve focus after filter/toggle submissions, use keyboard-operable controls, semantic headings/table captions and labelled regions, visible focus indicators, sufficient contrast, and accessible chart text. On phones, stack KPI/category cards and make the workload table horizontally scrollable or convert rows to labelled cards without losing headers/associations. Respect the shared reduced-motion rule.

## Test cases

- [ ] Officer page load, refresh, toggle, and CSV requests force the signed-in account's officer ID even when a different ID is supplied in the query/form; no other officer's data appears in the rendered response.
- [ ] Supervisor can request All officers and one selected Officer; invalid IDs and non-officer accounts are rejected, and the selector is hidden for Officers.
- [ ] Summary and category endpoints apply both inclusive task-date boundaries and officer scope consistently; all three categories appear with zeroes when no records match, with no Long-term value. Verify category share percentages against full report units, not a category-local total.
- [ ] Completed count/units require `IsCompleted` and an inclusive in-range completion date; test both range boundaries and a completion outside the range. Summary/workload rate is completed count / task count, and is 0% with no tasks. Category completion rate is completed units / category units, and is zero with no category units. Verify completion metrics respect officer filtering.
- [ ] Workload contains every Officer, including zero-unit officers, for team scope; a single-officer filter returns only that row.
- [ ] Exactly 2,800 units sets `isFlagged = true`; 2,799 does not. Confirm the page visibly labels the threshold rather than relying on color.
- [ ] No matching records returns a successful zero/empty report, categories remain present, and CSV has its header but no data rows.
- [ ] Malformed dates, `from > to`, unknown officer ID, and supervisor/admin account used as `officerId` return `400` and do not produce success-shaped fallback data.
- [ ] An Officer asking the web page for another officer's data receives only their own scope; separately document/test that a direct unauthenticated API request can still change `officerId` until API authentication is implemented.
- [ ] Suggestions are generated for the selected period/scope; toggling a valid suggestion changes its in-memory state and response; unknown or out-of-scope IDs return `404`; state is expected to reset after API restart.
- [ ] CSV content type, attachment, header, row values, and date/officer filters match the JSON contract; reconcile CSV task/unit/completed totals against summary, category, and workload values under identical filters; no `Long-term` category is exported.
- [ ] API/data/store failures render a recoverable page error and do not masquerade as an empty dataset or successful toggle.
- [ ] Accessibility checks cover labels, keyboard operation, focus handling, live announcements, text alternatives for visualizations, contrast, threshold warning text, and phone layout.

## Missing foundations and conflicts to resolve

- Persisted tasks, task ownership/assignees, historical task dates, and a units definition do not exist. These block production-grade Insights and require agreement with the task owner; hours are not a substitute for units.
- The user-facing page has cookie authentication and staff roles, but API controllers have no authentication. Officer-only filtering can be enforced in the web page handlers as requested, but direct API access remains a known data-exposure limitation until API auth is added.
- `ITodaySampleTaskSource` is the present interface name; the requested `ITodayTaskSource` does not exist. Keep Today untouched and use the current interface only through the Insights adapter.
- `CurrentUserService` and `StubCurrentUserService` are both registered for `ICurrentUserService` in web startup. Resolve this registration conflict for Insights so scope derives from the real signed-in request account; do not add a separate Insights identity source.
- Ops Centre already has an officer directory and sample workload mapping, but it maps task ownership to Ashton only and calculates load in hours. Do not reuse that mapping or describe its hours as Insights units; replace both only when the shared task model is agreed.
- The existing API supports string categories and the task enum already excludes Long-term. Preserve these three values across Today, Ops Centre, and Insights; coordinate any future category changes across features.
- In-memory suggestion state is intentionally non-durable and process-local. If supervisors need durable/shared toggle preferences, confirm their meaning and scope first; only then decide whether a persistence table is warranted.
