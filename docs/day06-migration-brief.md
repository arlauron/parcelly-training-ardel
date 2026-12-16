# Day 6 — A required column on a live table with 400,000 rows

Self-administered. Branch: `day-06-hub`. About 3 hours after the course work.

Operations wants every parcel to belong to a hub, so each hub sees its own work. You add `parcels.hub_id`
(required, foreign key to `hubs`). In production the table is busy all day and has 40 million rows, so the change
must not lock it for minutes and must be safe to roll back at every step. Your local table has 400,000 rows; act as if it were production.

## The rule (from the PM, Slack, quoted)

> "A parcel's hub is its courier's hub. If nobody is assigned yet, use the hub for the customer's city
> (`docs/day06-city-hubs.csv`). Tagbilaran and Dumaguete have no hub yet, so route those to CEB-1 until the new
> hubs open. If something doesn't fit any of these, don't guess. Tell me how many and we decide."

## Steps

1. **Plan first.** `docs/day06-release-plan.md`: the order of migrations, code deploys and the backfill, what each step locks, how long you expect it to take, how you check it worked, and how you roll back **each** step. Include: what happens if the new code deploys before the first migration? Before the backfill finishes?
2. **Expand migration** (`AddParcelHubExpand`): nullable `hub_id`, and a `city_hubs` table loaded from the CSV. No NOT NULL, no default.
3. **Code** that writes `hub_id` for every new or changed parcel: on create (city rule) and on assign (courier's hub). Tests for both.
4. **Backfill** existing rows in batches (for example 20,000 ids per batch, committed one by one) as `sql/day06-backfill.sql` or a command in the app. It must be safe to run twice. Record how long it took and the row count per batch.
5. **Verify**: zero NULLs, row counts per hub, and how many parcels got their hub from each rule (courier / city / CEB-1 fallback). Paste the queries and results.
6. **Contract migration** (`AddParcelHubContract`): make `hub_id` NOT NULL and add the foreign key and an index. **Read what EF generates before you run it**: check every argument EF filled in for you, and ask what it would do to a row you forgot to backfill. Rewrite it so that:
   - it stops with a clear error if any `hub_id` is still NULL,
   - the foreign key is added without a long lock on `parcels` (look up `NOT VALID` and `VALIDATE CONSTRAINT`),
   - the index is built without blocking writes (`CREATE INDEX CONCURRENTLY`, which cannot run inside a transaction; EF has an option for that, and a warning you should read).
7. Run `Down()` of the contract migration, then `Up()` again, to prove the rollback works.

## Deliverable

`day-06-hub-pr`: PR with both migrations, the backfill, the code change with tests, `docs/day06-release-plan.md`,
the verification results and the timing. (The SQL script a DBA would run is generated on Day 8, with the runbook.)
