# Shared Database (Faith)

## Goal
One database for the whole group, so accounts, buddy pairs, tasks and everything else live in one place instead of each feature keeping its own sample data. Set up with the Users and Activity Log tables and sample accounts. Teammates add their own tables to the same database.

Out of scope: each teammate's own tables (Tasks is Avriel's, buddy requests Jiayi's, ops alerts Weile's), migrations, a hosted database server.

## Tables
SQLite file `EMServices.api/App_Data/ems.db`, made automatically the first time the API runs. Not uploaded to GitHub (App_Data is in .gitignore).

| Table | Purpose | Key fields |
|---|---|---|
| Accounts | One row per user | Id, Name (unique, not case sensitive), PasswordHash, Role, BuddyId, FailedAttempts, LockedUntil, CreatedAt |
| ActivityLog | One row per action | Id, UserName, Action, At (UTC) |

Sample data (`Data/DemoData.cs`), all passwords `demo123`: Ashton and Weile (Estate Officers, buddies), Joden (Supervisor), Admin (Admin).

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| POST | api/accounts/login | Check name and password, lockout after 3 wrong |
| GET | api/accounts | All accounts |
| GET | api/accounts/{id} | One account |
| GET | api/accounts/by-name/{name} | Find by name |
| POST | api/accounts | Create an Estate Officer |
| POST | api/accounts/{id}/check-password | Is this password right |
| PUT | api/accounts/{id}/password | Set a new password (also unlocks) |
| POST | api/accounts/{id}/unlock | Unlock a locked account |
| POST | api/accounts/{id}/reset-password | Make a temporary password |
| PUT | api/accounts/{id} | Change name or role |
| POST | api/accounts/{id}/buddy | Pair two officers |
| DELETE | api/accounts/{id} | Delete an officer |
| POST | api/accounts/reset-demo | Put the sample accounts back |
| GET | api/activity?q= | Search the activity log |
| POST | api/activity | Write to the activity log |

## Rules
- The API owns the data. EMServices.web only talks to it through API clients, the same way Today does.
- The password hash never leaves the API.
- Names are unique and not case sensitive.
- Only officers have buddies. Pairing two officers clears both of their old pairs.
- Only officer accounts can be deleted. Deleting one clears their buddy's pair.
- Changing an officer to another role clears their buddy pair.

## Adding your table (teammates)
1. Add your entity class in `EMServices.api/Models/Entities/`.
2. Add a `DbSet` for it in `EMServices.api/Data/EmsDbContext.cs`, beside the commented Tasks line.
3. Optional: add sample rows in `Data/DemoData.cs`.
4. Inject `EmsDbContext` into your service, replacing your in-memory list.
5. Stop the API, delete `EMServices.api/App_Data/ems.db`, and run the API again so the new table is created.

Need the signed in officer's buddy or the officer list in the API? Inject `AccountService` and use `BuddyNameOf(name)` or `OfficerNames()`.

## Test cases
Automated in `EMServices.tests/Accounts/AccountServiceTests.cs` (real SQLite, in memory):
- [x] Seed makes 4 accounts, Ashton and Weile are buddies
- [x] Passwords are stored hashed
- [x] Sign in works, in any letter case
- [x] Unknown name is reported
- [x] 3rd wrong password locks, even the right password is refused while locked
- [x] Unlock lets a locked account sign in
- [x] New accounts are officers, names are unique, short passwords refused
- [x] Pairing buddies breaks the old pairs
- [x] Only officers can be buddies or deleted
- [x] Deleting an officer unassigns their buddy
- [x] Officer changed to supervisor loses their buddy pair
- [x] Reset password gives a working temporary password
- [x] Activity log search matches person or action
- [x] Reset demo puts the sample accounts back
