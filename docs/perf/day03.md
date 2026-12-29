
# Part A — Dispatcher Board Performance Baseline

## 1. Endpoint Benchmark

I ran `Parcelly.Perf` against `GET /couriers/42/board?pageSize=50` to measure the original board.

After one warm-up request, the tool measured 10 requests. All 10 returned HTTP 200 and executed 273 SQL queries each.

| Metric | Result |
|---|---:|
| Median server time | 73 ms |
| Median client time | 74 ms |
| SQL queries per request | 273 |
| Response size | 8,068 bytes |

## 2. SQL Sent by the Board

The board first fetched all open parcels for courier 42. I used this equivalent SQL to measure the main query:

```sql
SELECT p.*
FROM parcels AS p
WHERE p.courier_id = 42
  AND p.status IN ('created', 'assigned', 'out_for_delivery');
```

The query returned **136 parcels**.

For each parcel, the EF Core log showed two additional commands.

**Customer lookup:**

```sql
SELECT c.id, c.city, c.created_at, c.email, c.name, c.phone
FROM customers AS c
WHERE c.id = @customerId
LIMIT 1;
```

**Delivery attempt count:**

```sql
SELECT count(*)::int
FROM delivery_attempts AS d
WHERE d.parcel_id = @parcelId;
```

This accounts for all **273 queries per request**:

- 1 query to retrieve parcels.
- 136 queries to retrieve customer information.
- 136 queries to count delivery attempts.

The service sorted the parcels by creation time and applied `pageSize=50` in memory, after completing the lookups for all 136 parcels.

## 3. Baseline Execution Plan

I ran `EXPLAIN (ANALYZE, BUFFERS)` on the main parcel query for courier 42.

The query had no SQL `ORDER BY` or `LIMIT` because the original service handled sorting and paging in C#.

```sql
EXPLAIN (ANALYZE, BUFFERS)
SELECT p.*
FROM parcels AS p
WHERE p.courier_id = 42
  AND p.status IN ('created', 'assigned', 'out_for_delivery');
```

**Execution plan:**

```text
Gather  (cost=1000.00..18871.73 rows=174 width=74)
        (actual time=28.808..41.880 rows=136 loops=1)
  Workers Planned: 2
  Workers Launched: 2
  Buffers: shared hit=2886 read=12260
  ->  Parallel Seq Scan on parcels p
        (cost=0.00..17854.33 rows=72 width=74)
        (actual time=11.983..21.931 rows=45 loops=3)
        Filter: ((courier_id = 42) AND
                 (status = ANY ('{created,assigned,out_for_delivery}'::text[])))
        Rows Removed by Filter: 133288
        Buffers: shared hit=2886 read=12260
Planning Time: 0.371 ms
Execution Time: 41.974 ms
```

### Execution Plan Analysis

PostgreSQL used a **parallel sequential scan** on the `parcels` table.

Across three scan loops, it filtered out approximately **399,864 rows** (133,288 per loop on average) to return 136 matching parcels.

The query recorded:

- **2,886 shared buffer hits**
- **12,260 shared buffer reads**
- **41.974 ms execution time**

No sort appeared in the execution plan because sorting was performed in the application.

### Baseline Findings

The main parcel query took **41.974 ms** in this standalone execution.

The **73 ms median server time** from `Parcelly.Perf` measures the complete board request, including the repeated customer lookups and delivery attempt counts.

The baseline identified three performance issues:

1. **N+1 queries:** The service executed 273 SQL queries per request because customer information and delivery attempt counts were retrieved separately for each parcel.
2. **In-memory pagination:** All 136 open parcels were loaded before applying `pageSize=50`, resulting in unnecessary data retrieval and processing.
3. **Sequential scanning:** PostgreSQL scanned approximately 400,000 parcels to retrieve only 136 matching rows, indicating an opportunity to improve query performance through indexing.

These findings establish the baseline for comparing performance after implementing query projection, database-level keyset pagination, and indexing.
