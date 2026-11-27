# Engineering foundation

## FND-01 — boundaries

ASP.NET Core modular monolith: Identity, Commerce, Operations, Features, Data and Infrastructure. React/Vite consumes JSON APIs. Keep existing domain logic in backend services; UI may expose available actions but cannot authorize them.

## FND-02 — workflow

Placed → Picking → Picked → Packed → ReadyForPickup → Assigned → Accepted → OutForDelivery → Delivered.

Placed/Picking may become Cancelled through the dedicated customer endpoint. All other skips and repeats are rejected. Picking assigns the picker. Assignment records the rider. Item verification precedes Picked; a passed quality check precedes ReadyForPickup. Pickup code precedes OutForDelivery; delivery proof and confirmed online payment precede Delivered.

## FND-03 — data and money

The server calculates order prices and validates the entire request before inventory mutation. A successful order reserves inventory and clears the cart. Customer plus idempotency key defines a retry scope. Production concurrency, fulfillment consumption and cash/refund reconciliation need relational tests before rollout.

## FND-04 — API behavior

400: invalid input. 401: unauthenticated. 403: forbidden ownership/role. 404: absent or inaccessible customer record. 409: state or business conflict. Client operations must await server success, retain confirmed data on failure and prevent duplicate submissions. Never insert sample records into failed reads.

## FND-05 — verification

- `dotnet build backend/Minto.sln`
- `dotnet test backend/Minto.sln`
- `npm run build` in `frontend/apps/minto`
- Run MVP acceptance scripts in Development. Testcontainers/PostgreSQL and browser E2E are independent release gates.

## FND-06 — configuration

Development account credentials are for localhost only. The existing production identity, JWT/database fallbacks, CORS, schema initialization and seeding require hardening. Do not use the development compose file as a production deployment. Never commit provider secrets or real identity documents.

## FND-07 — source organization

New connected staff flows: `StaffWorkspace.tsx`. Customer order/address/support flows: `CustomerServices.tsx`. Shared client transport: `minto-api.ts`. Shared visual tokens: `mvp.css`. Existing commerce and management screens remain in `main.tsx`; legacy unmounted sample components still need cleanup.
