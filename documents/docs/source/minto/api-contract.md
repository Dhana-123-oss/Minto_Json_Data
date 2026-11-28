# Minto API contract

**Purpose:** document the implemented HTTP contract and identify planned API boundaries without presenting proposals as live endpoints.
**Audience:** frontend engineers, backend engineers, QA, integrators.
**Prerequisites:** read [architecture](architecture.md), [run locally](run-locally.md), and inspect Swagger at `/swagger` in Development.

## 1. API conventions

The current API is rooted at `/api/v1`. It uses JSON, JWT bearer authentication for protected routes, UUID order/product identifiers, and string enum values. Development Swagger is generated from endpoint metadata. There is no separate generated OpenAPI client contract yet.

Include `Idempotency-Key` on order creation. The API returns a previously created order for the same customer/key. Clients must preserve the key for retries of the same logical request and generate a new key for a new checkout attempt.

## 2. Authentication

Implemented Development-only routes:

| Method and route | Access | Behavior |
|---|---|---|
| `POST /api/v1/identity/login` | Anonymous | Seeded development email/password login; disabled outside Development. |
| `POST /api/v1/identity/otp/request` | Anonymous | Issues a fixed demo OTP for a seeded user in Development only. |
| `POST /api/v1/identity/otp/verify` | Anonymous | Verifies the development challenge and returns a JWT. |
| `GET /api/v1/identity/me` | Authenticated | Returns the current user ID, email, and role. |

Example development OTP request:

```http
POST /api/v1/identity/otp/request
Content-Type: application/json

{"phone":"9876543212"}
```

Example response (Development only):

```json
{"challengeId":"b18e1a24-3e8c-49f7-9a75-a2a2392d7b55","expiresAt":"2026-11-28T12:05:00Z","demoCode":"123456"}
```

The production OTP provider, refresh-token rotation, device/session revocation, and customer sign-in lifecycle remain roadmap work. Never use the development response shape as proof of production OTP security.

## 3. Implemented endpoint catalog

### Commerce

| Method | Route | Role | Notes |
|---|---|---|---|
| `GET` | `/api/v1/commerce/products` | Customer | Active catalog. |
| `GET` | `/api/v1/commerce/cart` | Customer | Current user's cart. |
| `PUT` | `/api/v1/commerce/cart/items/{productId}` | Customer | Set quantity for product. |
| `DELETE` | `/api/v1/commerce/cart/items/{productId}` | Customer | Remove product. |
| `POST` | `/api/v1/commerce/orders` | Customer | Creates order and reserves inventory; accepts `Idempotency-Key`. |
| `GET` | `/api/v1/commerce/orders` | Customer | Current user's orders. |
| `GET` | `/api/v1/commerce/orders/{id}` | Customer | Order detail; ownership must be enforced. |
| `POST` | `/api/v1/commerce/orders/{id}/transition` | Customer group | Route exists, but operational transitions are intended for picker/rider routes; use role-scoped routes. |

Order request:

```http
POST /api/v1/commerce/orders
Authorization: Bearer <access-token>
Idempotency-Key: checkout-8a25b4b0
Content-Type: application/json

{"address":"12 Market Road, Bengaluru","paymentMethod":"COD","lines":[{"productId":"73d8db63-2b80-46fa-87f1-e72bb7039497","quantity":2}]}
```

Response example (abridged):

```json
{
  "id":"c5b72b8a-36c2-4d13-9873-2d597872bcbc",
  "status":"Placed",
  "paymentMethod":"COD",
  "paymentCompleted":false,
  "total":118.00,
  "lines":[{"productId":"73d8db63-2b80-46fa-87f1-e72bb7039497","productName":"Milk","quantity":2,"unitPrice":59.00}]
}
```

### Operations

| Method | Route | Role | Notes |
|---|---|---|---|
| `GET` | `/api/v1/operations/picker/queue` | Picker/Admin | Orders available for picker work. |
| `POST` | `/api/v1/operations/picker/orders/{id}/transition` | Picker/Admin | Picker state transition. |
| `GET` | `/api/v1/operations/rider/queue` | Rider/Admin | Orders available for rider work. |
| `POST` | `/api/v1/operations/rider/orders/{id}/transition` | Rider/Admin | Rider state transition. |
| `GET` | `/api/v1/operations/admin/summary` | Admin | Admin operational summary. |
| `GET` | `/api/v1/operations/admin/orders` | Admin | Operational order list. |

Transition request body currently includes `status`, `actorId`, and optional `pickupCode`. The authenticated identity should be the authoritative actor; do not trust client-supplied actor IDs. The current implementation derives actor identity from the JWT in the operational handler.

### Feature routes

Feature routes are grouped under `/api/v1/features` and generally require authentication. They include order picking checklist and item verification, replacement proposals/reviews, delivery proof and location, tracking, partner KYC/availability, inventory alerts, complaints/refunds, shifts, settlements, reports, coupons, loyalty, push subscription, quality checks, handover, addresses, reviews, support, payments, cancellation, stores/catalog administration, staff assignment, audit, order timeline, assignment, dashboard, and notifications. Check `FeatureEndpoints.cs` and Swagger for exact payloads and per-handler role checks; this broad group is not equivalent to a complete production RBAC policy system.

## 4. Error behavior

| HTTP | Meaning in current API |
|---|---|
| `400` | Invalid request or argument, such as invalid line quantity. |
| `401` | Missing/invalid authentication or OTP. |
| `403` | Role, ownership, or assigned-staff check failed. |
| `404` | Entity not found. |
| `409` | Invalid state transition or business conflict such as unavailable stock. |
| `503` | Production login/OTP integration is not configured. |

The exception middleware returns Problem Details. Development may include exception detail; production responses should remain non-sensitive. Stable machine-readable application error codes are a follow-up requirement.

## 5. SignalR

Hub route: `/hubs/tracking`. The hub exposes `SubscribeToOrder(orderId)` to join an order group. The current order transition handler sends `order.updated` with order ID and status. Clients should fetch order details through REST after an event; events are notifications, not an authoritative event log. Production authorization for group membership and location broadcast must be strengthened before exposing this hub to real users.

```ts
connection.on("order.updated", (event: { orderId: string; status: string }) => {
  // Re-fetch authorized order details through REST.
});
await connection.invoke("SubscribeToOrder", orderId);
```

## 6. Versioning and compatibility

Keep existing routes under `/api/v1`. Additive optional response fields are preferred; changing enum values or request meaning requires a versioned migration plan. Publish OpenAPI in CI, review breaking diffs, and generate typed clients for all five web applications as a roadmap item.

## Next steps

- [Architecture](architecture.md) · [Flows](flows.md) · [Security](security.md) · [Testing](testing.md)
