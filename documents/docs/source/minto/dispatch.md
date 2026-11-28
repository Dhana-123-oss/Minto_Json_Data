# Dispatch and store allocation

**Purpose:** specify a safe, explainable store/partner matching policy for the quick-commerce MVP.
**Audience:** backend, operations, QA, platform teams.
**Prerequisites:** [Architecture](architecture.md), [Data model](data-model.md), [API contract](api-contract.md).

## Status and operating assumptions

This is the proposed production dispatch design. The current repository contains store, rider availability and order assignment records, but it does not yet implement a robust nearest-partner allocator with geospatial filtering, reservations, leases, and race-safe acceptance. Do not describe automatic dispatch as completed until the acceptance criteria below pass against PostgreSQL.

## Store selection

For each order, find eligible stores in the delivery zone and rank candidates by: store open, serviceable route distance, sufficient sellable inventory, predicted picker queue, and estimated delivery time. Choose the store with the lowest feasible end-to-end estimate, not merely the nearest straight-line distance. Reserve inventory transactionally at checkout or store assignment; reject candidates whose reservations fail and evaluate the next candidate.

## Partner assignment algorithm

1. Read the drop-off coordinate and selected store coordinate; validate both and the requested service zone.
2. Query online, KYC-approved, non-suspended partners with a fresh location, no active conflicting delivery (unless batching is explicitly enabled), and within configured pickup radius.
3. Rank by route ETA to store, then active workload, recent assignment count, and deterministic partner ID tie-breaker. Apply fairness/earnings constraints separately from ETA so they are measurable and configurable.
4. Create a short-lived assignment offer with an idempotent assignment ID and an expiry timestamp. Publish an offer to the partner's authorized SignalR group.
5. Accept only one partner using an atomic conditional update/transaction. First valid accept wins; stale or concurrent accepts receive `409`.
6. If rejected or timed out, mark the offer expired and offer to the next candidate. Retry with bounded backoff; then escalate to store/admin queue rather than silently losing the order.
7. On pickup verification, transition into delivery and expose location updates only to authorized order participants. Stop live tracking and expire retained high-frequency location after delivery according to retention policy.

```mermaid
sequenceDiagram
    participant C as Customer API
    participant O as Order module
    participant S as Store allocator
    participant D as Dispatch worker
    participant V as Valkey (optional)
    participant P as Partner PWA
    C->>O: Place order + idempotency key
    O->>S: Select store with zone and stock
    S-->>O: Store + inventory reservation
    O->>D: OrderPacked event (outbox)
    D->>V: Read fresh candidate locations (or DB fallback)
    D->>P: Expiring assignment offer
    P-->>D: Accept / reject
    D->>O: Atomic assignment result
    O-->>C: Authorized order status event
```

## Location freshness and fallback

Valkey is a cache/ephemeral location index, not the durable source of order status. Define a maximum location age (initial proposal: 60 seconds), heartbeat interval, and stale-partner exclusion. When Valkey is disabled, query persisted latest partner location with a stricter freshness limit. If no eligible partner exists, keep the order in a visible ready queue and alert store operations; do not fabricate an assignment or promise a delivery ETA.

## Required invariants

- One active delivery task per order unless explicitly modeled as a split/batch.
- One active accepted assignment per delivery task.
- Partner must be active, KYC approved, online, and eligible for the order zone.
- Assignment accept/reject operations are idempotent and race-safe.
- Order status changes and dispatch events are persisted before broadcast (outbox pattern).
- Do not expose partner/customer phone numbers or exact location to unauthorized roles.

## Verification checklist

Test nearest eligible candidate, stale location exclusion, zone boundary, offline/KYC rejection, simultaneous accepts, offer expiry, reject-then-next candidate, no-candidate escalation, duplicate event delivery, Valkey outage, store closure, and inventory reservation rollback. Use PostgreSQL concurrency tests; EF InMemory is insufficient to prove atomic assignment.

## Next steps

- [Flows](flows.md) · [Database](data-model.md) · [Security](security.md) · [MVP roadmap](mvp-roadmap.md)
