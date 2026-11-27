# MVP 2 — durable and production-connected operations

MVP 2 is a roadmap, not a list of completed integrations.

| Requirement | Capability | Prerequisites / acceptance |
|---|---|---|
| REQ-INT-01 | Production authentication and SMS/WhatsApp OTP | Provider, rate limits, account lifecycle, secret management; disable seeded identities outside Development |
| REQ-INT-02 | Online payment and refunds | Signed webhooks, reconciliation, idempotency and provider sandbox tests; browser success is never proof of payment |
| REQ-INT-03 | Wallet and payouts | Provider ledger, settlement controls, verified beneficiary setup and reconciliation |
| REQ-INT-04 | Maps and routing | Provider credentials, route errors, consent and location-retention policy |
| REQ-INT-05 | Camera/barcode/QR and object storage | Product barcode master, upload limits, signed URLs, retention, permissions and scan fallback |
| REQ-INT-06 | Push/chat/support agents | Delivery workers, consent, authorization, retries, observability and service ownership |
| REQ-INT-07 | KYC and face verification | Approved provider, restricted document access, review audit, retention and consent |
| REQ-DATA-01 | PostgreSQL deployment | Versioned migrations, verified upgrade/rollback, backup/restore, concurrent inventory and assignment tests |
| REQ-AUTO-01 | Recurring orders | Scheduler, service area/stock checks, opt-out, payment consent and idempotent run keys |

## Migration sequence

1. Freeze and review the domain schema; generate an initial migration and compare it with the existing SQL reference.
2. Provision a nonproduction PostgreSQL database and apply migrations from a clean state.
3. Validate customer/idempotency composite uniqueness, inventory versions, money precision and relationship constraints.
4. Run relational integration tests and concurrent checkout/assignment scenarios; test restore before cutover.
5. Remove automatic production seed/schema creation. Supply production connection/auth/CORS configuration from deployment secrets.
6. Run the release acceptance scripts against the target environment before traffic is enabled.

## Operational risks

InMemory passing tests do not prove relational atomicity. Replacement approval currently records a decision; price and inventory substitution require further verification. Refund approval is not money movement. Delivery status is not a complete cash ledger. Stored document references are not verified identities. Each must have a separately tested implementation before being described as production-complete.
