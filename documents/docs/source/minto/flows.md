# Minto end-to-end flows

**Purpose:** describe key customer and operations sequences, including current implementation boundaries.
**Audience:** product, engineering, QA, support operations.
**Prerequisites:** [API contract](api-contract.md), [Data model](data-model.md), [Dispatch](dispatch.md).

## Order → picker → partner → rating

The diagram shows the target business flow. Current implementation has order creation, inventory reservation, picker/rider state transitions, quality checks, handover/delivery proof, and rating endpoints. Automated dispatch and payment-provider confirmation are not yet complete. Rating is a post-delivery feedback record, not a terminal order status.

```mermaid
sequenceDiagram
    actor Customer
    participant API as Minto API
    participant DB as PostgreSQL
    participant Picker
    participant Dispatch
    participant Partner as Delivery partner
    Customer->>API: POST order + Idempotency-Key
    API->>DB: Validate items, reserve stock, persist order + outbox
    DB-->>API: Commit
    API-->>Customer: 201 Placed
    Picker->>API: Claim and verify order lines
    API->>DB: Persist Picking / Picked / Packed
    Picker->>API: Quality check and mark ready
    API-->>Customer: SignalR order.updated
    Dispatch->>API: Select/offer partner (target behavior)
    Partner->>API: Accept assignment and verify pickup code
    API->>DB: Record handover and delivery task
    Partner->>API: Submit delivery proof and customer code
    API->>DB: Persist Delivered + event
    Customer->>API: Submit rating
    API->>DB: Persist rating against delivered order
```

### Current transition contract

The implemented enum path is `Placed → Picking → Picked → Packed → ReadyForPickup → Assigned → Accepted → OutForDelivery → Delivered`; `Cancelled` also exists. `Rated` is not an order status. The customer rating should be an associated record linked to a delivered order. Some feature endpoint behavior has bespoke checks, so Swagger and implementation tests are the source of truth.

## Cancellation

Cancellation must be checked against the current order state and actor permission. Release stock reservations and reverse any wallet/payment authorization exactly once. If a payment has settled, create an auditable refund request and only mark refund complete after provider confirmation. In the current code, a cancellation route exists, but the complete payment reversal/refund workflow is not a production-ready guarantee.

```mermaid
sequenceDiagram
    actor Customer
    participant API
    participant Order
    participant Stock
    participant Payment
    Customer->>API: Request cancellation with reason
    API->>Order: Validate ownership, state, policy
    alt Cancellation allowed before dispatch
        Order->>Stock: Release reserved quantity once
        Order->>Payment: Void authorization or create refund request
        API-->>Customer: Cancellation accepted / refund pending
    else Not allowed automatically
        API-->>Customer: Conflict; route to support
    end
    Payment-->>API: Provider-confirmed result (when applicable)
    API->>Order: Append audit/status event
```

## Refund and dispute

A complaint is a support/dispute record; a refund request is a separate financial decision. Require an authorized reviewer, amount bounded by captured/paid value, reason, idempotency key, and maker-checker separation for high-risk cases. Record provider reference and reconcile independently. Do not count an approved request as a completed payment refund.

```mermaid
sequenceDiagram
    actor Customer
    participant Support
    participant Reviewer
    participant API
    participant Gateway as Payment provider
    Customer->>API: Open complaint / refund request
    API->>Support: Record case and evidence reference
    Support->>Reviewer: Queue for review
    Reviewer->>API: Approve or reject with reason
    alt Approved
        API->>Gateway: Initiate idempotent refund
        Gateway-->>API: Confirmed / failed / pending
        API->>API: Persist provider event and audit record
        API-->>Customer: Refund status
    else Rejected
        API-->>Customer: Decision and support path
    end
```

## Real-time status and tracking

SignalR events tell clients to refresh; REST remains authoritative. The current `TrackingHub` allows joining an order group by ID and should receive server-side ownership checks before production. Location writes and retention need explicit throttling, authorization, and privacy controls.

## Next steps

- [Dispatch](dispatch.md) · [API contract](api-contract.md) · [Security](security.md) · [MVP roadmap](mvp-roadmap.md)
