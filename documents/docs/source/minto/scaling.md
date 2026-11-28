# Scaling plan: 10K to 1M orders/day

**Purpose:** give a measured scaling path for Minto without premature microservices or unsupported capacity promises.
**Audience:** architects, platform engineers, product/release owners.
**Prerequisites:** [Architecture](architecture.md), [Deployment](deployment-and-operations.md), [Operations runbook](operations-runbook.md), [Testing](testing.md).

## Sizing premise

Daily order totals do not determine peak concurrency by themselves. Traffic profile, promotion spikes, fulfillment geography, catalog size, partner location frequency, and payment provider latency drive capacity. Define a peak multiplier and workload mix, load test it, then size infrastructure from measurements. Keep the modular monolith until profiling proves a boundary needs independent scaling.

## Stage 1 — up to 10K orders/day

- One modular API deployment with at least two instances when availability requires it; managed PostgreSQL with backups, connection pooling and tested migrations.
- Use indexes for customer order history, store/status operational queues, inventory lookup, payment event deduplication, and recent location lookup.
- Keep checkout and inventory reservation in a short database transaction; publish side effects through outbox workers.
- Cache catalog/read-heavy data with Valkey only after cache invalidation/TTL is defined; PostgreSQL remains source of truth.
- Measure API p95/p99, DB connections/slow queries, order creation latency, stock conflicts, outbox age, and delivery assignment latency.

## Stage 2 — 10K to 100K orders/day

- Add horizontal API instances behind a load balancer; externalize rate limit/session/distributed coordination if needed.
- Scale background workers independently for notification, payment webhook, outbox and dispatch work. Use RabbitMQ only with durable queues, deduplication, retry limits and dead-letter monitoring.
- Partition high-volume event/location retention by time/store only after query and maintenance evidence. Keep orders/payments ledger integrity in PostgreSQL.
- Add read replicas or reporting read models for expensive analytics; never serve stale replica data for checkout stock/payment decisions.
- Run promotion spike, database failover, queue backlog, cache outage, and webhook replay tests.

## Stage 3 — 100K to 1M orders/day

- Use multi-AZ managed PostgreSQL with workload isolation, connection pooler, query plan review, partitioning/archival, backup restore drills and tested failover. Determine if write sharding or regional data placement is needed from measured saturation—not a daily-order label.
- Separate independent workers and potentially extract dispatch/notification/analytics into services only where ownership, scaling, or failure isolation demonstrates benefit. Define event contracts and outbox/inbox before extraction.
- Use regional store/zone routing; dispatch workers partition work by zone, with lease/claim semantics and idempotent assignment. Avoid broadcasting all partner locations globally.
- Use queue backpressure, bounded retries, circuit breakers, provider quotas, autoscaling from queue depth/latency, and graceful degradation (pause checkout/zone rather than oversell).
- Build analytics on event/read-model pipeline; enforce PII minimization/retention, access controls, and data governance across regions.
- Complete disaster recovery, load/soak tests, capacity reviews, security review, and cost monitoring at target peak and failure conditions.

## Scale gates

| Gate | Evidence required |
|---|---|
| API horizontal scaling | Stateless API behavior, shared signing/config/secrets, multi-instance SignalR scale-out strategy tested. |
| Database scale-up | Query plans, pool metrics, lock contention, backup/restore and failover evidence. |
| Async worker scale | At-least-once delivery safe through idempotency; outbox lag and dead-letter alerts tested. |
| Dispatch partitioning | Single-assignment invariant holds under concurrent workers; zone-level fairness and no-candidate fallback operational. |
| Service extraction | Written bottleneck/ownership case, data ownership rules, API/event contract, rollback plan, and measurable benefit. |

## Next steps

- [Dispatch](dispatch.md) · [Operations](operations-runbook.md) · [Testing](testing.md) · [MVP roadmap](mvp-roadmap.md)
