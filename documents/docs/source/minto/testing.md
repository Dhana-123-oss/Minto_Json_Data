# Testing strategy

**Purpose:** ensure order, stock, money, authorization, and delivery behavior is correct across local and production-like providers.
**Audience:** developers, QA, release owners.
**Prerequisites:** [API contract](api-contract.md), [Flows](flows.md), [Security](security.md).

## Test layers

| Layer | Scope | Provider/tooling |
|---|---|---|
| Unit | State machine, pricing/fee rules, eligibility, validation, retry decisions | xUnit; pure domain/application code |
| API/handler | Endpoint contract, role policy, response mapping | ASP.NET test host; isolated EF InMemory where suitable |
| Integration | PostgreSQL constraints, migrations, transactions, concurrency, outbox | Disposable PostgreSQL container or dedicated CI service |
| Contract | OpenAPI compatibility and generated client types | OpenAPI diff/check in CI |
| Frontend | Components, role routing, loading/error/empty states | Vitest/React Testing Library to be added/configured |
| E2E | Customer checkout through picker, rider, delivery and rating | Playwright against seeded test environment; not production credentials |
| Resilience | Provider timeout, duplicate webhook/event, queue outage, stale location | Controlled fault injection in nonproduction |

## Critical scenarios

- Concurrent checkouts against the final inventory quantity: one succeeds; stock never goes negative.
- Same idempotency key retry produces one order and one inventory reservation.
- Illegal transition, cross-customer order access, wrong picker/rider, and guessed SignalR group are denied.
- Cannot mark picked until all quantities are verified; cannot ready without passing quality; cannot deliver without required pickup/delivery proof.
- Duplicate payment webhook/refund request is processed once.
- Cancellation releases inventory once and does not claim refund before provider confirmation.
- PostgreSQL migration applies cleanly to empty DB and upgrades supported prior schema; restore rehearsal succeeds.
- SignalR disconnect/reconnect triggers REST resync; duplicate notifications do not corrupt UI state.

## Running current backend tests

```powershell
cd backend
dotnet test Minto.sln
```

Current backend tests primarily exercise EF Core InMemory. They do not replace PostgreSQL integration tests for relational transactions, constraints, migration correctness, or concurrency. Frontend test scripts and full browser E2E remain to be established in the workspace.

## CI release gates

Build and test the solution; run lint/typecheck/build for all five Vite apps; apply migrations to a clean PostgreSQL service; run integration and authorization suites; validate OpenAPI; scan dependencies and secrets; publish artifacts only after gates pass.

## Next steps

- [MVP roadmap](mvp-roadmap.md) · [Security](security.md) · [Deployment and operations](deployment-and-operations.md)
