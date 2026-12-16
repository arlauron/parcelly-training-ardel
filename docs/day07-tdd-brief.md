# Day 7 — Delivery attempts, test-first

Self-administered. Branch: `day-07-attempts`. About 3 hours after the course work.

Couriers record each delivery attempt from the app. Build the rules **test-first**: for each rule, commit a
failing test, then the code that makes it pass, then refactor if needed. Your commit history is part of the
deliverable: a reviewer must see the red commit before the green one for every rule.

## Design (keep these names so the tests read the same for everyone)

- `DeliveryAttemptPolicy` in `src/Parcelly.Api/Domain/`, constructed with a `TimeProvider`. Method:
  `AttemptDecision Decide(string parcelStatus, int failedAttemptsSoFar, AttemptRequest request)`
- `AttemptRequest(string Outcome, string? Note, DateOnly? RescheduleFor)`
- `AttemptDecision(bool Accepted, string? Error, string? NewStatus, DateTimeOffset? DeliveredAt, DateOnly? RescheduleFor)`
- `AttemptService` in `src/Parcelly.Api/Services/`: finds the parcel, counts its failed attempts, asks the policy,
  saves the attempt and the new status. It talks to storage through an interface (`IAttemptStore`) so the unit
  tests use a hand-written fake, not the database.

## Rules

| | Rule |
|---|---|
| R1 | Only a parcel that is `out_for_delivery` can get an attempt. |
| R2 | Outcome `delivered`: status becomes `delivered`, `DeliveredAt` = now (from the `TimeProvider`). |
| R3 | Outcome `failed` needs a note of 3–200 characters (after trimming). |
| R4 | The 3rd failed attempt sends the parcel back: status `returned`, no reschedule date needed. After the 1st or 2nd failed attempt the parcel stays `out_for_delivery` and `RescheduleFor` is required. |
| R5 | `RescheduleFor` is 1 to 5 days after today **in Manila time**, and not a Sunday. |
| R6 | Attempts are only accepted from 08:00 to before 20:00 Manila time. |
| — | Any other outcome is rejected. |

## Rules for your tests

- Use `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`, already referenced). No test reads the real clock.
- Every boundary has a test on both sides: 08:00 and 07:59, 20:00 and 19:59, +1 and +5 days, +6 days, today, a Sunday, notes of 2 and 3 characters, 2 and 3 failed attempts.
- At least one test where "today" in Manila is a different date than "today" in UTC.
- `AttemptService` tests use your fake store: the 3rd failure saves the attempt and returns the parcel; a rejected attempt saves nothing; an unknown parcel is handled.
- Write down in the PR which things you chose **not** to unit test, and why.

## Stretch

Wire `POST /parcels/{id}/attempts` to `AttemptService` (EF implementation of `IAttemptStore`, 404/409/400 mapped through your Day 4 error handling).

## Deliverable

`day-07-attempts-pr`: PR with the policy, the service, the fake, the tests, `git log --oneline` for the branch
in the description (red before green per rule), and `dotnet test` output with coverage numbers
(`dotnet test /p:CollectCoverage=true` after adding `coverlet.msbuild`, or the `--collect "XPlat Code Coverage"` collector).
