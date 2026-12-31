# Buddy handover (Jiayi)

## Goal
Let an officer take over a buddy's task, or ask the buddy to cover a whole day.
Out of scope: week view, rebalance, database, login (buddy replies use demo buttons).

## Tables
No database yet. Data is held in memory until the shared task table exists.
| Table | Purpose | Key fields |
|---|---|---|
| BuddyTask (in memory) | Tasks that can change owner | Id, Owner, ScheduledDate, Status |
| HandoverRecord (in memory) | History of each change | TaskTitle, From, To, Action, Reason, At |

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| GET | api/buddy | Buddy board and history |
| POST | api/buddy/takeover | Take one of the buddy's open tasks |
| POST | api/buddy/handover | Request cover for one day |
| POST | api/buddy/respond | Buddy accepts or declines |

## Rules
- A reason of 5 to 200 characters is required.
- Take over is immediate; only the buddy's open tasks can be taken.
- Hand over sets tasks to PendingTakeover until the buddy answers.
- A day in the past cannot be handed over.

## Test cases
- [ ] Take over changes the owner and records it
- [ ] Missing reason, own task and unknown task are rejected
- [ ] Hand over makes tasks pending
- [ ] Past or empty day is rejected
- [ ] Accept and decline work once only

## AI use
Code drafted with Claude, then run and reviewed by me.
