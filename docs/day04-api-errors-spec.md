# Day 4 — POST /parcels and /assign: validation, business rules, errors

Self-administered. Branch: `day-04-api`. About 3 hours after the course work.

Try these on the current code first and write down what happens (status code and body) in the PR description:

- `POST /parcels` with `{"customerId":5,"serviceLevel":"express","weightGrams":500,"status":"delivered"}`
- `POST /parcels` with `{"customerId":999999,"serviceLevel":"overnight","weightGrams":-1}`
- `POST /parcels/999999/assign` with `{"courierId":3}`

## The contract after today

### POST /parcels

Request body (JSON, nothing else accepted; an unknown property such as `status` is a 400):

| Field | Rule |
|---|---|
| `customerId` | required, positive, must exist |
| `serviceLevel` | required, `standard` / `express` / `same_day` |
| `weightGrams` | required, 1–30,000 |
| `declaredValueCents` | optional, 0–50,000,000, default 0 |

| Case | Response |
|---|---|
| Valid | **201 Created**, `Location: /parcels/{id}`, body = the parcel (status `created`, a real tracking code) |
| Invalid field or unknown property | **400**, validation Problem Details naming the field |
| Customer does not exist | **422**, Problem Details |

### POST /parcels/{id}/assign  `{"courierId": 7}`

| Case | Response |
|---|---|
| Assigned | **200**, the parcel (status `assigned`) |
| `courierId` missing or not positive | **400** |
| Parcel does not exist | **404** |
| Courier does not exist or is inactive | **422** |
| Parcel is not `created` | **409** |
| Courier already has `max_active_parcels` open parcels (courier 7 in the seed has 150) | **409**, `type` ends with `courier-at-capacity` |

The capacity rule and the status rule are business rules: they live in the service, not in the controller.

### Every error

- Problem Details (RFC 9457), `Content-Type: application/problem+json`, with `traceId`.
- No stack traces, exception messages or SQL in any response outside Development. Remove the `try/catch` that returns `ex.ToString()`.
- One place maps errors: `AddProblemDetails()` plus an `IExceptionHandler` (or result types the controller maps). Your choice; explain it in the PR.
- Unexpected exceptions are **logged** with the exception and answered with a generic 500.

## Tests

Integration tests in `tests/Parcelly.IntegrationTests` (copy the pattern in `HealthAndParcelTests.cs`): the 201 case,
each 400 field rule, 422 unknown customer, 404, 409 not-created, 409 at capacity (assert the parcel did not change),
and that a 404 body contains no exception text. Each test class gets its own empty database.

## Stretch (only after the above)

Two dispatchers assign to the same courier at the same moment when it has one slot left. Make that safe
(transaction plus `SELECT ... FOR UPDATE` on the courier row, or another approach you can explain).

## Watch out

Validation attributes on a C# `record` go on the constructor parameter, not on `[property: ...]`. Try it and read the error.

## Deliverable

`day-04-api-pr`: PR with the DTOs, validation, service rules, error handling, tests, and the before/after behaviour of the three requests above.
