# Day 2 — Make the database protect itself

Self-administered. Branch: `day-02-schema`. About 3 hours after the course work.

The `parcels` table came over from an old system in 2025. Nothing in the database stops bad rows: no foreign
keys, no checks, no unique tracking codes. Today you find the bad data, decide what to do with each kind, and
add the rules so it cannot come back.

## Part 1 — SQL drills (45 min)

Write each query in `sql/day02-queries.sql` and paste its result under it as a comment (`-- 8 rows: ...`).
Use any SQL client (psql, DBeaver, Azure Data Studio, VS Code PostgreSQL extension). Write the SQL yourself.

1. Open parcels (`assigned` or `out_for_delivery`) per hub, through the courier's hub, largest first.
2. Couriers with zero open parcels. Include their `is_active` flag. (A plain JOIN will miss them.)
3. The board in SQL: courier 42's open parcels per service level, with the count and the oldest `created_at`.
4. Top 5 customers by number of `returned` parcels. Break ties by customer id.
5. Average hours from `created_at` to `delivered_at` per service level, for delivered parcels created in October 2026 (Manila time). Ignore rows with no `delivered_at`. Does anything in the result look wrong?
6. How many parcels are `out_for_delivery` with 2 or more delivery attempts? *(If your EM has told you Day 2's fallback applies, this one is optional.)*

## Part 2 — Find the bad data (45 min)

In `sql/day02-bad-data.sql`, one query per rule below that returns the rows breaking it, with the count:

| Rule | |
|---|---|
| R1 | `parcels.courier_id` points to a real courier (or is NULL) |
| R2 | `parcels.customer_id` points to a real customer |
| R3 | `status` is one of the six statuses, exactly (lower case, no spaces) |
| R4 | `service_level` is `standard`, `express` or `same_day` |
| R5 | `tracking_code` is unique |
| R6 | `weight_grams` is positive |
| R7 | a `delivered` parcel has a `delivered_at` |
| R8 | every `delivery_attempts.parcel_id` points to a real parcel |
| R9 | customer email is unique, ignoring upper/lower case |

## Part 3 — Decide, then enforce (90 min)

1. `docs/day02-data-decisions.md`: for each rule, how many rows break it, and what you do with them: **fix**, **delete**, or **keep and mark**, and why. Deleting delivery history is rarely right. Where the right answer is a business decision (for example what `lost?` should become), write who should decide and what you did until they do.
2. Add the rules to the EF model in `ParcellyDbContext` (foreign keys with `HasOne<T>().WithMany().HasForeignKey(...)`, `HasIndex(...).IsUnique()`, `ToTable(t => t.HasCheckConstraint(...))`). Then `dotnet ef migrations add AddIntegrityConstraints --project src/Parcelly.Api --output-dir Data/Migrations`.
3. **Read the generated migration before you run it.** It will fail on today's data. Put your data fixes at the top of `Up()` with `migrationBuilder.Sql(...)`, before the constraints. The case-insensitive unique email needs raw SQL: `CREATE UNIQUE INDEX ... ON customers (lower(email))`.
4. `dotnet ef database update --project src/Parcelly.Api`. Then try one bad insert or update per rule in psql and paste each error message into the PR description.
   **Prove the clean-up worked:** re-run every Part 2 query after the migration (each must return 0 rows) and paste the results, plus the row counts of `parcels`, `customers` and `delivery_attempts` before and after. A migration that changes data without proof is not done.
5. EF adds an index for each foreign key. List the indexes it added in the PR description; Day 3 builds on them.
6. `docs/erd.md`: a Mermaid `erDiagram` of the five tables with keys and relationships.

Run the existing tests (`dotnet test`). The two example integration tests insert their own rows; fix them if your new rules reject their data.

## Deliverable

`day-02-schema-pr`: PR with `sql/day02-queries.sql`, `sql/day02-bad-data.sql` (results as comments),
`docs/day02-data-decisions.md`, the migration, the model changes, `docs/erd.md`, and the rejected-insert errors in the description.
