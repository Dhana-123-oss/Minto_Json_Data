# MVP roadmap and release gates

**Purpose:** phase delivery into a reliable quick-commerce pilot without representing unbuilt integrations as complete.
**Audience:** product owner, engineering, operations, QA.
**Prerequisites:** [Product overview](product-overview.md), [Coverage](coverage.md), [Deployment and operations](deployment-and-operations.md).

## Guiding rule

The repository is an operational prototype with customer, picker, rider, and admin surfaces plus manager/store functionality in progress. Phase gates below are proposed acceptance criteria, not current completion claims. Confirm priorities, business SLA, launch geography, and payment/legal obligations before committing dates.

## Phase 1 — Single-zone controlled pilot

**Goal:** prove the full order lifecycle with one or a few stores, staff oversight, COD or explicitly approved sandbox payment, and observable operational queues.

Scope: customer catalog/cart/checkout/order history; picker queue, barcode check-off, quality and handover; rider assignment, pickup and delivery proof; basic store inventory and admin oversight; JWT dev identities isolated from production; PostgreSQL migrations; SignalR status updates; logging/health checks.

Acceptance:
1. Concurrent checkout cannot oversell available inventory in PostgreSQL integration tests.
2. Same customer/idempotency key retry returns one logical order; different key makes a distinct attempt.
3. Picker/rider transitions enforce role, ownership, legal order state, pickup and delivery proof.
4. Customer sees only own order/address/proof and receives authorized status updates.
5. Cancellation and refund decisions have recorded actor and reason; no fake provider refund is reported as completed.
6. Backup restore and migration upgrade are rehearsed; operational staff can find stuck orders.

Out of scope: automated city-wide dispatch, automatic 10-minute guarantee, production OTP, stored cards, automated payout settlement, multi-region active-active.

## Phase 2 — Production-connected local scale

**Goal:** launch controlled live commerce with provider integrations and bounded automated dispatch.

Scope: production OTP/identity, Razorpay verified payment/webhooks and refunds, object storage for images/KYC, Valkey-backed live location/cache behind flags, dispatch offers with expiry/fallback, inventory reconciliation, push/SMS/email delivery workers, role/store-scoped authorization, dashboards and alerting.

Acceptance: provider sandbox-to-production checklist signed off; webhooks idempotent and reconciled; assignment race tests pass on PostgreSQL; stale locations excluded; operations can recover from Valkey/RabbitMQ/provider outage; privacy retention and incident runbooks approved.

## Phase 3 — Multi-zone scale and resilience

**Goal:** scale to multiple zones/stores and sustained high daily order volumes based on measured demand.

Scope: queue-based asynchronous work, outbox/inbox deduplication, horizontal API/worker scaling, store capacity-aware allocation, partner incentives/payout reconciliation, analytics read models, load testing, SLOs, disaster recovery, and selective module extraction only where bottlenecks justify it.

Acceptance: capacity targets are measured at agreed workload; no lost order/payment state under worker retries; restore objectives demonstrated; scaling and degradation runbooks exercised; metrics expose order funnel, pick SLA, dispatch latency, delivery SLA, cancellations, and provider failures.

## Release governance

Every phase requires a named owner, test evidence, migration/rollback plan, privacy/security review, observable operational metrics, and explicit list of known limitations. A feature is not “done” because its screen exists; its server authorization, durable state, failure behavior, and tests must be complete.

## Next steps

- [MVP 1](mvp1.md) · [MVP 2](mvp2.md) · [Dispatch](dispatch.md) · [Testing](testing.md)
