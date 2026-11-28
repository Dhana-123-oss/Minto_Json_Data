# Minto glossary

**Purpose:** define consistent product and engineering language.
**Audience:** all contributors and operators.
**Prerequisites:** [Product overview](product-overview.md).

| Term | Meaning |
|---|---|
| Dark store | Store/fulfilment location serving nearby online orders, not necessarily a customer-facing shop. |
| PWA | Responsive installable web application served by the React/Vite frontend. |
| Picker | Store-scoped worker who verifies ordered items, packs them, and hands over the order. |
| Delivery partner / rider | Worker assigned to transport a packed order to its customer. |
| Reservation | Quantity held for an order so it cannot be sold to another checkout. |
| Idempotency key | Client-provided stable request identifier that prevents duplicate logical mutations on retry. |
| Outbox | Durable record written with business data and later published to integrations/queues. |
| SignalR group | Server-managed set of real-time connections authorized to receive a category of updates. |
| KYC | Identity/document verification process for delivery partners. |
| Valkey | Redis-compatible optional cache and ephemeral location/queue service. |
| SLA | Agreed operational target, such as picking or delivery time; not a customer promise unless measured and approved. |
| InMemory provider | EF Core test/development store; it does not reproduce PostgreSQL semantics. |

## Next steps

- [Start here](start-here.md) · [Product overview](product-overview.md) · [Decisions](decisions.md)
