# Day 9 — Production incident: find it, size it, tell people

Self-administered. Branch: `day-09-incident`. About 4 hours including Part D.

**Thursday 2026-11-12, 20:05.** The dispatch lead posts: *"Board is down for half my dispatchers since around 6.
Some get errors, the rest wait forever. Davao also says they got logged out. What's going on?"*
You are the developer on call. Release 1.9.0 went out at 18:05.

Files in this folder:

| File | What it is |
|---|---|
| `app-logs.jsonl` | Request logs 17:00–20:00, one JSON object per line, plus the deployment marker |
| `pg-stat-statements.csv` | Database query statistics before and after 18:05 |
| `courier-history.csv` | Per courier: hub, parcels all time, open now (production numbers) |
| `release-1.9.0-migration.cs.txt` | The migration that shipped with 1.9.0 |

Keep any scripts you write in `scripts/day09/`.

## Part A — Findings (90 min) → `docs/day09-incident/findings.md`

1. **Timeline**: first error, release time, when the errors stop (if they do).
2. **Cause**, with at least three independent pieces of evidence from the files. Say how sure you are.
3. **What it is not**: at least one thing in the files that looks related and is not. Show why.
4. **Impact**, as numbers: failed board requests after the release (count and % of board requests), couriers whose
   boards failed, dispatchers affected, p95 board time before and after, which couriers are affected and why those.
5. **Next 15 minutes**: exactly what you would do now, in order, including what you would *not* do and why
   (for example: is rolling back 1.9.0 with its `Down()` the safest fix?).
6. **Prevention**: two changes: one in the code or tests that would have failed CI before release, one in how we
   review or release.

## Part B — Tell people (30 min)

- `update-to-lead.md`: the message you post in the dispatch channel **now**, under 150 words, no jargon:
  what is broken, since when, who is affected, what you are doing, what you need and from whom, when the next update comes.
- `ticket.md`: the follow-up ticket for the team (title, impact, cause, fix, prevention, acceptance criteria).

## Part C — Code (60 min)

1. `GET /health/ready`: 200 when the database answers, 503 when it does not (`AddHealthChecks().AddDbContextCheck<...>()`), with tests for both.
2. The prevention test from A6, if it is a test: it must fail when the board index is missing and pass when it exists.

## Part D — The export that got slow (30 min, written) → `docs/day09-incident/export-slowdown.md`

A different, quieter problem from the same week: *"The nightly parcel export used to take 2 minutes. Since last week it
takes 50. Nobody deployed anything."* List the four most likely causes you would check, in order, and for each say exactly
how you would check it in PostgreSQL (which query, view or command, and what result would confirm it).

## Deliverables (one PR is fine)

- `day-09-incident-findings`: `docs/day09-incident/findings.md`, `export-slowdown.md` + `scripts/day09/*`
- `day-09-update-and-ticket`: `update-to-lead.md` and `ticket.md`
- `day-09-ready-pr`: `/health/ready` with tests, plus the prevention test
