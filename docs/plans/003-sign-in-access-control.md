# Sign In and Access Control (Faith)

## Goal
Real sign in for the Smart Work Planner, role based access for Officer, Supervisor and Admin, and the account pages for each role. Replaces `StubCurrentUserService`, so the header shows whoever is signed in.

Out of scope: emailing the verification code (shown on screen in demo mode), Microsoft sign in, a Manager role (added once EM Services confirms what it needs).

## Tables
Stored in the shared SQLite database in EMServices.api (see `004-shared-database.md`). The web pages reach it through `Services/Auth/AccountApiClient.cs`.

| Table | Purpose | Key fields |
|---|---|---|
| Account | One user | Id, Name, PasswordHash, Role (Officer, Supervisor, Admin), BuddyId, FailedAttempts, LockedUntil, CreatedAt |
| ActivityEntry | Activity log line | Id, UserName, Action, At (UTC) |

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| GET/POST | /Auth/Index | Sign in step 1: name and password, lockout |
| GET/POST | /Auth/Verify | Sign in step 2: 6 digit code |
| GET/POST | /Auth/Register | Create account (always Estate Officer) |
| GET/POST | /Auth/ForgotPassword | 3 step reset: find, verify code, new password |
| POST | /Auth/SignOut | Logout button, My Account, idle timer |
| GET | /Auth/AccessDenied | Wrong role |
| GET/POST | /Auth/Account | My Account: details, change password, sign out |
| GET | /ActivityLog/Index | Activity log with search (Supervisor, Admin) |
| GET | /Officers/Index | Manage Officers (Supervisor) |
| GET/POST | /Officers/AssignBuddy/{id} | Pair two officers, warns when pairs break |
| GET/POST | /Officers/DeleteAccount/{id} | Delete an officer, pick who takes their tasks |
| GET | /Admin/Index | All accounts with status (Admin) |
| GET/POST | /Admin/EditAccount/{id} | Unlock, reset password, fix name or role (Admin) |
| GET | /keep-alive | Refreshes the cookie from the idle warning |

## Rules
- Every page needs sign in. Only the Auth sign in pages and Error are open.
- Daily work folders (Today, Planner, Tasks, WeekView, Buddy, OpsCentre, Insights) need Officer or Supervisor. Admin can't open them.
- `/Officers` needs Supervisor. `/Admin` needs Admin. `/ActivityLog` needs Supervisor or Admin.
- The menu hides links using `Roles` on each `NavMenuItem`, but Program.cs is what actually blocks the page.
- Passwords are hashed with ASP.NET `PasswordHasher`. Minimum 5 characters.
- 3 wrong passwords lock the account for 60 seconds. Admin can unlock straight away.
- Sign in needs password plus a 6 digit code (5 minutes, 5 tries). `DemoMode` in appsettings.json shows the code on screen.
- Idle: "Still there?" at 4 minutes, signed out at 5. The cookie also expires after 5 minutes without a request.
- A deleted account, or one whose role was changed, is signed out on its next request.
- New accounts are always Estate Officer. Only Admin can change a role. Admin can't change their own role.
- Supervisors manage people (buddies, removing officers). Admins fix accounts but don't assign buddies or see tasks.
- Every sign in, sign out, lockout, reset, buddy change, deletion and admin fix is written to the activity log.
- Lockout, password hashing and the "new accounts are officers" rule run in the API (`Services/Accounts/AccountService.cs`), so they can't be skipped from the web side.
- If the API isn't running, sign in shows "Server not running" instead of crashing.

## For teammates
- Signed in user in a page: `User.Identity.Name`, `User.IsInRole("Supervisor")`, or `User.UserId()` with `@using EMServices.Web.Services.Auth`.
- Header user: keep using `ICurrentUserService`. It now returns the real user.
- Log an action from a web page: inject `AccountApiClient` and call `await LogAsync(User.Identity!.Name!, "Reassigned: Inspect loose handrail")`. From the API: inject `AccountService` and call `Log(...)`.
- Hooks: search `Teammates` for where tasks move on account delete and where buddy notifications go.

## Demo accounts
All passwords `demo123`: Ashton (Estate Officer, buddy Weile), Weile (Estate Officer, buddy Ashton), Joden (Supervisor), Admin (Admin). "Reset demo data" on the sign in page restores them.

## Test cases
- [ ] Empty sign in shows two errors. Unknown name shows "No account found".
- [ ] 3 wrong passwords lock the account with a 60 second countdown.
- [ ] Right password goes to Verify. Wrong code errors. Right code goes to Today (Admin goes to Accounts).
- [ ] Header shows the real name, role and buddy. Logout signs out.
- [ ] Officer menu has no Manage Officers, Accounts or Activity Log. Typing those links shows Access denied.
- [ ] Supervisor sees Manage Officers and Activity Log, not Accounts.
- [ ] Assign buddy warns when pairs break and needs "I understand".
- [ ] Delete officer needs a task owner and the confirm box.
- [ ] Admin sees Accounts, Notifications, Activity Log, My Account only. Today shows Access denied.
- [ ] Admin unlock, reset password (temporary password works), and role change (that user is signed out).
- [ ] Create account: under 5 characters errors, otherwise makes an Estate Officer.
- [ ] Forgot password: 3 steps, mismatched passwords error.
- [ ] Idle 4 minutes shows "Still there?", 5 minutes signs out.
- [ ] My Account changes password.
