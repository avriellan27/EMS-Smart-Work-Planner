# EM Services Smart Work Planner

Reusable .NET 10 solution shell with an ASP.NET Core Web API (`EMServices.api`) and an ASP.NET Core Razor Pages application (`EMServices.web`). The Web project keeps the explicit `Main` startup style. Feature pages are placeholders; the shell does not implement feature logic.

## Run the solution

1. Open `EMSERVICES.slnx` in Visual Studio.
2. Right-click the solution and choose **Configure Startup Projects**.
3. Select **Multiple startup projects** and set both `EMServices.api` and `EMServices.web` to **Start**.
4. Apply the settings and press **F5**.

The Web app redirects its root URL to the Today placeholder. Bootstrap, Bootstrap Icons, and the theme assets are served locally.

## Folders and owners

| Area | Pages | Owner | Extension points |
|---|---|---|---|
| Auth | Login and verification code | Faith | `Pages/Auth`, `Models/Auth`, `Services/Auth`, `wwwroot/js/auth` |
| Activity Log | Activity history | Faith | `Pages/ActivityLog`, `Models/ActivityLog`, `Services/ActivityLog`, `wwwroot/js/activity-log` |
| Today | Daily overview | Ashton | `Pages/Today`, `Models/Today`, `Services/Today`, `wwwroot/js/today` |
| Tasks | Personal tasks | Avriel | `Pages/Tasks`, `Models/Tasks`, `Services/Tasks`, `wwwroot/js/tasks` |
| Planner | Planning | Jiayi | `Pages/Planner`, `Models/Planner`, `Services/Planner`, `wwwroot/js/planner` |
| Week View | Weekly planning | Jiayi | `Pages/WeekView`, `Models/WeekView`, `Services/WeekView`, `wwwroot/js/week-view` |
| Buddy | Buddy collaboration | Jiayi | `Pages/Buddy`, `Models/Buddy`, `Services/Buddy`, `wwwroot/js/buddy` |
| Notifications | Notifications | Jiayi | `Pages/Notifications`, `Models/Notifications`, `Services/Notifications`, `wwwroot/js/notifications` |
| Ops Centre | Operations coordination | Weile | `Pages/OpsCentre`, `Models/OpsCentre`, `Services/OpsCentre`, `wwwroot/js/ops-centre` |
| Insights | Operational insights | Weile | `Pages/Insights`, `Models/Insights`, `Services/Insights`, `wwwroot/js/insights` |

Shared Razor components live in `EMServices.web/Pages/Shared`; menu configuration is in `EMServices.web/Navigation/NavMenu.cs`; temporary user and unread-count providers are in `EMServices.web/Services/Stubs`.

The API project organizes controllers in `EMServices.api/Controllers`, business rules in `Services`, persistence code in `Data`, entities in `Models/Entities`, and request/response types in `Dtos`.

## How to add your page in 5 steps

1. Write a plan file in `docs/plans/` first (use `docs/plans/_TEMPLATE.md`).
2. Create a folder under `EMServices.web/Pages/<Area>/` and add a Razor Page plus its PageModel.
3. Set `ViewData["Title"]` and `ViewData["ActiveMenu"]` to the page title and menu item key.
4. Use `_PageHeader` for the page heading and `_EmptyState` for a placeholder until feature UI is ready.
5. If the page is a new menu destination, add one `NavMenuItem` line to the appropriate group in `EMServices.web/Navigation/NavMenu.cs`.
