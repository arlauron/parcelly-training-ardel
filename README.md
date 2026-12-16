# Parcelly dispatch API — Ardel's training repo

Parcelly is a fictional courier company with hubs across the Visayas and Mindanao. This ASP.NET Core 10 Web API
(EF Core 10, PostgreSQL 17) runs its dispatcher board, parcel creation and labels. It works, but it has the
problems a real two-year-old codebase has. Over the next two weeks you fix them, one day at a time.

> Practice material only. Every name, phone number and email in the data is fake.

## Setup (Day 1, about 30 minutes)

You need: .NET SDK 10 (`dotnet --version` shows 10.0.x), Git, VS Code or Visual Studio/Rider, and PostgreSQL 17.

1. Start PostgreSQL: `docker compose up -d`.
   No Docker on your laptop? Install PostgreSQL 17 directly (user/password/database `parcelly`), or run this
   compose file on a Pluralsight Cloud Server. Its state is wiped when the session ends; `seed --reset` rebuilds it in about a minute.
2. `dotnet tool restore` (installs `dotnet ef` for this repo)
3. `dotnet run --project src/Parcelly.Api -- seed` (applies migrations, loads 400,000 parcels; about a minute)
4. `dotnet test` → 9 tests pass (7 unit, 2 integration; the integration tests need the database from step 1)
5. `dotnet run --project src/Parcelly.Api` → API on http://localhost:5080. Try `GET /health`.

Start over at any time: `dotnet run --project src/Parcelly.Api -- seed --reset`.

## Endpoints today

| Endpoint | What it does |
|---|---|
| `GET /health` | Liveness |
| `GET /parcels/{id}` | One parcel |
| `POST /parcels` | Create a parcel |
| `POST /parcels/{id}/assign` | Assign a parcel to a courier |
| `GET /parcels/{id}/label` | Text for the shipping label |
| `GET /couriers/{courierId}/board` | Dispatcher board: a courier's open parcels, oldest first, grouped by service level |

## Measuring

In Development the API adds two response headers: `X-Query-Count` (SQL commands for that request) and `X-Elapsed-Ms`.
`dotnet run --project tools/Parcelly.Perf -- /couriers/42/board?pageSize=50` calls an endpoint 10 times and prints the median.

## Data model

`hubs`, `couriers` (each belongs to a hub, `max_active_parcels` = how many open parcels a courier can hold),
`customers`, `parcels` (status: `created`, `assigned`, `out_for_delivery`, `delivered`, `failed`, `returned`;
service level: `standard`, `express`, `same_day`), `delivery_attempts`. Open = created, assigned or out for delivery.

## Daily briefs

| Day | Brief |
|---|---|
| 2 | `docs/day02-schema-brief.md` |
| 3 | `docs/day03-slow-board.md` |
| 4 | `docs/day04-api-errors-spec.md` |
| 5 | `docs/day05-partial-500s/README.md` |
| 6 | `docs/day06-migration-brief.md` |
| 7 | `docs/day07-tdd-brief.md` |
| 8 | `docs/day08-ci-brief.md` |
| 9 | `docs/day09-incident/README.md` |
| 10 | `docs/day10-walkthrough.md` |

## How work flows

- `main` is protected: every change is a pull request from a `day-NN-topic` branch.
- PR description: **What changed / How I checked it / Risk**.
- CI (format, build with warnings as errors, unit tests) must be green. On Day 8 you add integration tests and a coverage gate.
- If yesterday's PR is not merged yet, branch from yesterday's branch and keep going.
- Run `dotnet format` before you push; CI fails on formatting differences.
