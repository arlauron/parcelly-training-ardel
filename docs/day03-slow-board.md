# Day 3 — The slow dispatcher board

Self-administered. Branch: `day-03-board` (from your Day 2 branch). About 3 hours after the course work.

Dispatchers say the board for courier 42 "spins". Find out why with numbers, fix every cause, and prove it with the same numbers.

## Part A — Measure first (30 min)

1. Run the API in Development, then `dotnet run --project tools/Parcelly.Perf -- /couriers/42/board?pageSize=50`. Write down median server time and SQL queries per request.
2. Turn on SQL logging for one request (set `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` in `appsettings.Development.json`) and look at what the board sends. Turn it back off.
3. Run `EXPLAIN (ANALYZE, BUFFERS)` in psql on the main query for courier 42 (open statuses, oldest first). Write down: scan type, rows read vs returned (`Rows Removed by Filter`), buffers, sort.

## Part B — Fix (2 hours)

The board must keep its meaning: a courier's open parcels, oldest first, grouped by service level, with customer name and attempt count.

1. **Queries per request.** Replace the per-parcel customer and attempt lookups with one query that projects what the board shows (`Select` into a record; `AsNoTracking`). Target: a fixed number of queries, not one per parcel.
2. **Paging in the database.** Today all open parcels load and are paged in memory. Page in SQL with a **keyset cursor** on `(created_at, id)`: the response returns `nextCursor` (opaque string, `null` on the last page) and the client sends `?cursor=...` for the next page. Remove `page`. Keep `pageSize`.
3. **Index.** Add an index through the EF model and a migration that lets PostgreSQL read courier 42's open parcels already in board order. In `docs/perf/day03.md`, explain the column order and why it beats the foreign-key index from Day 2. (A partial index with `HasFilter(...)` is one option; say why you chose yours.)
4. **Input.** `pageSize` 1–100 (default 50), a cursor that cannot be decoded, and an unknown courier get clear errors (400 for bad input, 404 for an unknown courier).
5. **Measure again** with the same tool, same courier, same page size, and run the same `EXPLAIN`. Put both tables and both plans in `docs/perf/day03.md`.
6. Tests: an integration test that walks all pages for a courier and gets each open parcel exactly once, oldest first; one test for a bad `pageSize`.

## Deliverable

`day-03-board-pr`: PR with the board changes, the index migration, the tests, and `docs/perf/day03.md` (before/after numbers and plans, index reasoning).
