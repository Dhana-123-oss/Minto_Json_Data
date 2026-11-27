# Minto operational workflows

The picker queue is exposed at `/api/v1/operations/picker/queue`, the rider queue at `/api/v1/operations/rider/queue`, and the admin summary at `/api/v1/operations/admin/summary`. Operational actors use role-scoped routes `/api/v1/operations/picker/orders/{id}/transition` and `/api/v1/operations/rider/orders/{id}/transition`; the actor is taken from the bearer token. The pickup code is generated at `ReadyForPickup` and verified before `OutForDelivery`.

The customer cart is persisted through `GET/PUT/DELETE /api/v1/commerce/cart`. Checkout reserves inventory and clears that server-side cart only after the order has been saved.

When `RabbitMq:Host` is configured, the hosted outbox publisher emits durable topic events through the `minto.events` exchange. When `Keycloak:Authority` is configured, the API enables JWT bearer authentication. Development mode keeps those integrations opt-in so the local customer MVP remains runnable without external credentials.
