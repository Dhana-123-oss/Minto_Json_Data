# Minto architecture

The MVP uses a modular monolith boundary so the workflow is executable in one process while preserving service seams for identity, commerce, inventory, store operations, delivery, and notifications. MediatR 12.5.0 provides CQRS dispatch. PostgreSQL is the system of record; RabbitMQ and Valkey are included in the local topology for integration events and ephemeral/idempotency state. Keycloak is the identity provider boundary. Traefik can front the services when deployed behind the production profile.

Every order transition is explicit and validated. Reservation and order creation share one database transaction. In a production deployment, the same transaction should also append an outbox record, then a publisher should deliver `OrderPlaced`, `InventoryReserved`, `OrderPicked`, `OrderReadyForPickup`, `RiderAssigned`, `OrderOutForDelivery`, and `OrderDelivered` events idempotently.
