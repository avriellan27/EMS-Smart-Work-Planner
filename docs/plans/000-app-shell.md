# EM Services Reusable App Shell

## Goal
Build a reusable, responsive Razor Pages application shell for EM Services teammates. The shell includes the shared layout, theme, accessible navigation, shared UI partials, notification/user stubs, and minimal placeholder pages for every menu item. It does not implement feature logic.

## Files and Components
- `EMServices.web/Pages/Shared/_Layout.cshtml`: sticky red application header, breadcrumb/title, user and notification display, responsive content container, menu and toast partials.
- `EMServices.web/Navigation/NavMenu.cs`: single source of truth for menu groups and entries (key, label, page path, icon).
- `EMServices.web/Pages/Shared/_MenuDropdown.cshtml` and `wwwroot/js/menu.js`: accessible dropdown with active-item styling, keyboard support, outside/Escape/item dismissal, and mobile overlay.
- `EMServices.web/wwwroot/css/theme.css`: EM Services theme variables and reusable component styles, loaded after Bootstrap.
- `EMServices.web/Pages/Shared`: page-header, empty-state, category-badge, and toast partials.
- `EMServices.web/Services/Stubs`: temporary current-user and unread-notification service interfaces/implementations, registered in the Web project's existing explicit `Main` startup.
- `EMServices.web/Pages/<Area>`: minimal `Index` Razor Pages for every menu destination, using `_PageHeader` and `_EmptyState`.
- `EMServices.web/Models/<Area>`, `Services/<Area>`, and `wwwroot/js/<area>`: area-specific extension points, with `.gitkeep` where empty.
- `EMServices.api/{Services,Data,Models/Entities,Dtos}`: API architecture extension points; no empty controllers.
- `docs/plans/_TEMPLATE.md`, `README.md`: planning and onboarding guidance.

## Folder Structure
```text
EMServices.web/
  Navigation/
  Models/<Area>/
  Pages/<Area>/Index.cshtml(.cs)
  Pages/Shared/
  Services/<Area>/
  Services/Stubs/
  wwwroot/css/
  wwwroot/js/<area>/
  wwwroot/lib/bootstrap-icons/
EMServices.api/
  Controllers/
  Data/
  Dtos/
  Models/Entities/
  Services/
docs/
  design/
  plans/
```

Page areas: `Auth`, `ActivityLog`, `Today`, `Tasks`, `Planner`, `WeekView`, `Buddy`, `Notifications`, `OpsCentre`, and `Insights`.

## Adding a Page
1. Write a plan in `docs/plans/` before implementation.
2. Add a folder under `EMServices.web/Pages/<Area>/` and create `Index.cshtml` plus its PageModel.
3. Set `ViewData["Title"]` and `ViewData["ActiveMenu"]` to the corresponding menu key.
4. Render `_PageHeader` and `_EmptyState` for a placeholder; replace the empty state with the page's UI when its feature is implemented.
5. For a new navigation entry, add one item to the appropriate group in `Navigation/NavMenu.cs`.

## Acceptance Checks
- Both projects keep explicit `Main` entry points and build.
- All menu links target existing Razor Pages, active menu items highlight, and the menu supports click, outside click, Escape, item selection, keyboard navigation, and the mobile overlay.
- Shared styling loads after Bootstrap and remains responsive from phone to desktop.
- No feature logic is added; temporary code is limited to the requested service stubs.
