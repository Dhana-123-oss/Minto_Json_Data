# Operations runbook

**Purpose:** provide minimum triage and escalation steps for running a controlled Minto pilot.
**Audience:** on-call engineer, store manager, support operations.
**Prerequisites:** production-like environment access, observability access, [Security](security.md), [Deployment](deployment-and-operations.md).

## Service signals and initial triage

| Signal | First action | Escalate when |
|---|---|---|
| API health check fails | Check deployment status, startup logs, database connectivity, and `/health`. | More than one instance unhealthy or recovery exceeds agreed SLO. |
| Orders stuck in Placed/ReadyForPickup | Check store open status, stock reservation, picker/partner queue, outbox/dispatch worker lag. Do not manually mutate DB. | No eligible staff/partner or backlog grows beyond store capacity. |
| Customer status not updating | Check SignalR connections and REST order detail. Reconnect clients and verify persisted order event. | Persisted state differs from UI or broadcast leaks cross-order data. |
| Payment pending/uncertain | Check provider dashboard/webhook delivery and internal payment event deduplication. Do not tell customer paid/refunded without confirmation. | Provider state conflicts with order or duplicate capture suspected. |
| Inventory mismatch | Pause affected SKU/store if necessary; compare inventory transactions, reservations, picks, cancellations. | Negative/oversold stock or untraceable adjustment. |
| Valkey/RabbitMQ unavailable | Confirm feature flag/fallback; preserve durable orders in PostgreSQL/outbox. Disable dependent live dispatch if unsafe. | Durable outbox grows, dispatch is unbounded, or fallback risks double assignment. |

## Incident procedure

1. Declare incident in the agreed channel; identify incident lead and impacted stores/roles.
2. Preserve evidence: request IDs, order IDs, timestamps, provider event IDs, sanitized logs. Never copy OTPs, tokens, or full payment/PII payloads into chat.
3. Mitigate with supported feature flags or operational queue controls. Avoid direct production DB edits.
4. For payment uncertainty, reconcile provider records before retry/refund; use idempotency key and maker/checker approval.
5. Communicate customer/store impact and next update time through approved channels.
6. After recovery, reconcile affected orders, inventory, payments, notifications, and assignments.
7. Record root cause, timeline, data impact, follow-up owner, and prevention action in incident review.

## Alerts to configure before live launch

- API 5xx rate, p95 latency, process restarts, health-check failures.
- PostgreSQL connection saturation, slow queries, storage, backup/restore status.
- Outbox oldest-unpublished age and queue retry/dead-letter count.
- Checkout failure/stock conflict rate; orders exceeding pick/dispatch/delivery SLA.
- Payment webhook signature failures, duplicate events, pending reconciliation age, refunds pending.
- SignalR connection failure rate and location update freshness; redact location values in alert payloads.

Set thresholds from baseline load tests and business-approved SLAs; do not invent a ten-minute guarantee based solely on an alert threshold.

## Recovery and escalation

Backups and recovery objectives must be defined and restore-tested before production. Escalate suspected PII exposure, payment inconsistency, cross-tenant/store access, duplicate capture, or safety incident immediately to the security/incident owner. Document who can disable checkout, pause a store, or stop dispatch, and ensure these controls are audited.

## Next steps

- [Deployment](deployment-and-operations.md) · [Security](security.md) · [MVP roadmap](mvp-roadmap.md)
