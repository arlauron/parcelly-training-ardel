# Day 8 — CI that blocks bad merges

Self-administered. Branch: `day-08-ci`. About 3 hours after the course work.

Today the CI runs formatting, build and unit tests. The integration tests only run on your laptop, and nothing
stops a merge when they fail. By the end of today a broken test blocks the merge, on GitHub, by rule.

1. **Integration job.** Add an `integration` job to `.github/workflows/ci.yml` with a PostgreSQL 17 **service container**
   (user, password and database `parcelly`, port 5432, a health check so tests wait for it). Set `PARCELLY_TEST_DB`
   for the job and run the integration tests.
2. **Coverage gate.** Collect coverage from the unit and integration tests together (merge them) and fail the job
   under **70% line coverage** of `Parcelly.Api`, excluding the generated `Migrations` folder. Upload the report as an artifact.
3. **Fill the gaps the coverage report shows** with tests that check behaviour, not lines: board paging and bad
   input, the label for a customer without a phone, the correlation id header, `hub_id` on create and assign. Each test class uses its own database; every test passes alone and in any order (`dotnet test --filter` one at a time to check).
4. **Required checks.** In your repo's ruleset (Settings → Rules), require both jobs (`checks`, `integration`) to pass before merging.
5. **Prove it.** Open a PR that breaks one integration test on purpose: the run is red and the Merge button is blocked.
   Screenshot both. Push the fix: green. Keep the run links.
6. **Runbook.** `docs/deploy/RUNBOOK.md`: environment variables the app needs (connection string, `ASPNETCORE_ENVIRONMENT`),
   the order of migrations versus code (use your Day 6 plan), how to check a release is healthy, how to roll back.
7. **The script a DBA would run.** `dotnet ef migrations script --idempotent -o artifacts/migrate.sql`. Read it: find your Day 6
   `CREATE INDEX CONCURRENTLY` and say in the runbook why it must not run inside a transaction. Link the file from the runbook.

## Deliverables

- `day-08-ci-pr`: PR with the workflow, the new tests, `docs/deploy/RUNBOOK.md` and `artifacts/migrate.sql`.
- `day-08-red-green-proof`: screenshots and run links of the red (merge blocked) and green runs.
