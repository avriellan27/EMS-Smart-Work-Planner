\# Plan 002: Move Up and Move Down



\## 1. Goal

Let an officer move a task up or down in today's ranked plan, while Safety tasks always stay above all other tasks.



\## 2. Rules

\- a. Move Up swaps a task with the one directly above it in today's ordered included tasks (scheduled tasks first, then overflow tasks). Move Down swaps it with the one directly below.

\- b. A move is rejected if any non-safety task would end up above a Safety task. Message: "Safety tasks must stay above other tasks."

\- c. Resident Urgent and Maintenance tasks can be freely reordered.

\- d. Moving the first task up is rejected with "This task is already first." Moving the last task down is rejected with "This task is already last."

\- e. A task id that is not in today's plan is rejected as not found.

\- f. After a move, times are recalculated with the existing scheduling rules, so a task can move into or out of the overflow list.



\## 3. Stored order

\- A custom order is a list of task ids per officer and date, kept by `IPlanOrderStore` (Get, Set, Clear).

\- The in-memory implementation is registered as a singleton and guarded by a lock, so two quick clicks cannot corrupt it.

\- If the stored ids do not exactly match today's included tasks, the stored order is ignored and the default ranking is used.

\- TODO(Database): replace when the team database exists.



\## 4. Engine change

\- `DailyPlanBuilder` gets an overload with an optional custom order. The default ranking is unchanged.

\- A pure class `PlanReorderRules` takes the ordered tasks, a task id and a direction. It returns success with the new order, or a failure reason: SafetyFirst, AlreadyFirst, AlreadyLast, NotFound.



\## 5. API

\- `GET api/plan/today` applies the stored order and returns `isReordered` (true when a custom order is applied).

\- `POST api/plan/move` takes `{ taskId, direction: "Up" or "Down" }`.

&#x20; - 200 with the updated plan.

&#x20; - 400 with ProblemDetails (title "Move not allowed", detail = the rule message).

&#x20; - 404 if the task is not found.

\- The officer id is the constant "ashton" with the comment "TODO(Faith): replace with the logged-in officer".



\## 6. Page

\- Each scheduled row gets Move Up and Move Down buttons (POST forms with anti-forgery tokens).

\- Move Up is disabled on the first row and Move Down on the last included task.

\- Guard messages show as a toast.

\- Out of scope: Accept Plan, Regenerate Plan, database, login.



\## 7. Tests (xUnit)

\- Neighbours swap in both directions.

\- The first task cannot move up and the last cannot move down.

\- A non-safety task cannot move above a Safety task.

\- A Safety task cannot move below a non-safety task.

\- Resident Urgent can move above Maintenance.

\- An unknown id is not found.

\- A reordered plan recalculates start times.

\- A stale stored order is ignored.

\- The last scheduled task moving down swaps with the first overflow task.

\- The store keeps separate orders per officer and date.

\- The controller returns 400 for a guard violation and 200 for a valid move.

