# Buddy handover (Jiayi)

## Goal
Make the Buddy page match the prototype: give one task or today's tasks to the paired buddy,
who accepts or declines within 2 minutes. The buddy's day plan is read only.
Out of scope: week view, rebalance, database, login (a demo link switches officer).

## Tables
No database yet. Data is held in memory until the shared task table exists.
| Table | Purpose | Key fields |
|---|---|---|
| BuddyTask (in memory) | Tasks that can change owner | Id, Owner, ScheduledDate, Status |
| BuddyRequest (in memory) | Waiting requests | Id, TaskId, From, To, Note, ExpiresAt |
| History (in memory) | Result of each request | At, Task, From, To, Result |

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| GET | api/buddy?officer= | Buddy board |
| POST | api/buddy/task | Give one task |
| POST | api/buddy/day | Hand over today's tasks |
| POST | api/buddy/respond | Accept or decline |
| POST | api/buddy/timeout | Demo: end the wait now |
| POST | api/buddy/reset | Demo: reset data |

## Rules
- Requests only go to the paired buddy. The note is optional, up to 200 characters.
- A task stays with the sender, as PendingTakeover, until the buddy accepts.
- An unanswered request returns after 2 minutes. The server enforces this.

## Test cases
- [ ] A sent task waits for the buddy
- [ ] No task, another officer's task and a long note are rejected
- [ ] Whole day sends every open task today
- [ ] Accept moves the task, decline does not
- [ ] Only the receiver can reply
- [ ] A request returns after 2 minutes

## AI use
Code drafted with Claude, then run and reviewed by me.

## Update: use the signed-in user
- Show the signed-in officer's name; take the buddy from the shared Accounts table.
- An officer with no buddy sees "No buddy assigned to you yet" and cannot send tasks.
- Remove the demo link, reset button and simulate timeout.
- Test case: sending without a buddy is rejected.
- Update: task list and buddy day plan use the Today page's task source.
- Client answers: keep handover records (Activity Log); show task category.
