# Day 5 — "Some users get 500s": find it from the logs, then fix it test-first

Self-administered. Branch: `day-05-logs`. Friday: integration day, plus the checkpoint video.

The hub clerks' message on Tuesday morning: *"Label printing is broken for some parcels. Others print fine.
Dispatch also says the board is slow and sometimes errors."* Operations exported two hours of production
request logs: `app-logs.jsonl` in this folder (one JSON object per line). The production database at that time
had the same data as your seeded database **before your Day 2 changes**; `seed --reset` gives you that state if you need it.

## Part A — Investigate (60 min) 

Use any tool that you script yourself (C# script, PowerShell `ConvertFrom-Json`, Python, `jq`, a SQL import). Keep the script in `scripts/day05/`.

1. Count requests by status code and by endpoint.
2. Group the 500s by endpoint and by exception location (`stack`). How many different problems are there?
3. For the label 500s: how many requests, how many different parcels, and what share of label requests failed?
   Does any parcel that failed ever succeed?
4. What do the failing parcels have in common? Look them up in the database. Prove it with a query, not a guess.
5. The board: is the slowness or the 499s the same problem? What is a 499 and who causes it here?
6. Write `findings.md` in this folder: each problem, the evidence, the cause, and how many users or parcels it affected.

## Part B — Fix test-first (60 min)

1. Write a **failing unit test** that reproduces the label 500 (call `LabelFormatter.Format` with what the failing parcels have). Commit it on its own: `test: reproduce label crash for ...`. Run it and keep the red output.
2. Fix it. What should the label show when there is no phone? Pick something a courier can act on and say why.
3. Make the test green and commit. Add tests for the other edge cases you can think of.
4. Fix the second 500 group if your Day 4 work has not already (then say so with the test that covers it).

## Part C — Logs we can use next time (90 min)

1. Switch the API to JSON console logs (`builder.Logging.AddJsonConsole(...)` with scopes).
2. Correlation id: middleware that reads `X-Correlation-Id` (or creates one), returns it on the response, and puts it in a logging scope so every log line of that request carries it.
3. One log line per request: method, route template (not the raw path), status, elapsed ms.
4. Unhandled exceptions are logged once, with the correlation id.
5. Never log phone numbers, emails, full request bodies or connection strings. Show three real log lines in the PR description.
6. Integration: create a parcel, assign it, print its label, all with one correlation id, and paste the matching log lines.

## Deliverables

- `day-05-logs-pr`: PR with `scripts/day05/`, `docs/day05-partial-500s/findings.md`, the red-then-green test commits, the fixes, JSON logging and correlation id.
- `day-05-checkpoint-video`: 5-minute video link (prompts in your training plan, Day 5 card).
