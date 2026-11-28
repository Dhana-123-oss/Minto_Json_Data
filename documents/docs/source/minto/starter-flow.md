# End-to-end starter flow

**Purpose:** connect the existing API workflow into a customer → picker → partner → rating slice, and identify what must be completed before production.
**Audience:** full-stack engineers and QA.
**Prerequisites:** [Getting started](getting-started.md), [API contract](api-contract.md), [Flows](flows.md), [Testing](testing.md).

## What exists today

The repository implements order creation with stock reservation and idempotency, role-specific picker/rider queues, guarded transitions, item barcode verification, quality check, pickup verification, delivery proof, SignalR status updates, and a rider-rating feature endpoint. The happy-path status enum is `Placed → Picking → Picked → Packed → ReadyForPickup → Assigned → Accepted → OutForDelivery → Delivered`. Rating is an associated record after delivery, not an order state.

## 1. Place an order

Customer calls `POST /api/v1/commerce/orders` with a bearer token and unique `Idempotency-Key`:

```json
{
  "address": "12 Market Road, Bengaluru",
  "paymentMethod": "COD",
  "lines": [{ "productId": "73d8db63-2b80-46fa-87f1-e72bb7039497", "quantity": 2 }]
}
```

The create handler validates address/lines and product/stock, reserves inventory, snapshots item name/unit price, writes order and outbox, clears the customer cart, then commits when using a relational provider. Do not treat the InMemory development run as proof of transaction atomicity.

## 2. Picker packs

Picker reads `/api/v1/operations/picker/queue`, claims/starts work through the picker transition route, loads `GET /api/v1/features/orders/{id}/picking-checklist`, and verifies each line through `POST /api/v1/features/orders/{id}/pick-items/{lineId}`.

Example scan request:

```json
{"barcode":"73d8db632b8046fa87f1e72bb7039497","quantity":2}
```

The current Development barcode fixture is the product GUID without hyphens. A production barcode master and camera integration are not implied. After every line is verified, advance to `Picked`, then `Packed`; record quality with `POST /api/v1/features/orders/{id}/quality-check`, then transition to `ReadyForPickup`. A passed freshness/damage/packing quality check is required.

## 3. Partner delivery

Partner queue is `GET /api/v1/operations/rider/queue`. Use the rider transition route for `Assigned` and `Accepted`. Picker/operations handover is `POST /api/v1/features/orders/{id}/handover`. To depart, transition to `OutForDelivery` with the pickup code. Submit delivery proof at `POST /api/v1/features/orders/{id}/delivery-proof`, then request `Delivered`. Online payment must be confirmed before delivery; COD is recorded at delivery in current prototype behavior.

Automatic nearest-partner offer/accept and secure delivery-code lifecycle require further hardening; see [Dispatch](dispatch.md) and [Security](security.md).

## 4. Customer tracks and rates

Connect to `/hubs/tracking`, invoke `SubscribeToOrder(orderId)` only after the server authorizes the customer/order relationship, listen for `order.updated`, then re-fetch `GET /api/v1/commerce/orders/{id}`. After `Delivered`, submit a rating using the documented feature endpoint `POST /api/v1/features/rider-ratings`; confirm ownership, order delivered state, and one-rating policy on the server.

## Sequence summary

```mermaid
sequenceDiagram
    actor Customer
    participant API
    participant DB
    participant Picker
    participant Partner
    Customer->>API: Create order + Idempotency-Key
    API->>DB: Validate/reserve stock + persist snapshot/outbox
    API-->>Customer: Placed order
    Picker->>API: Claim order, verify barcode quantities
    Picker->>API: Quality check + ReadyForPickup
    Partner->>API: Assign/accept + verify pickup code
    Partner->>API: Delivery proof + Delivered
    API-->>Customer: SignalR status event
    Customer->>API: Re-fetch order, submit rating
    API->>DB: Persist rating record
```

## Verification path

Run existing backend tests in `backend/Minto.sln`; add a PostgreSQL integration test for concurrent stock requests, plus an API-level test for role/ownership, transition preconditions, duplicate idempotency key, delivery proof, and rating only after delivery. Run browser E2E in a seeded nonproduction environment. Ensure admin/support can inspect a failed order without changing its state silently.

## Next steps

- [API contract](api-contract.md) · [Dispatch](dispatch.md) · [Security](security.md) · [Scaling](scaling.md)
