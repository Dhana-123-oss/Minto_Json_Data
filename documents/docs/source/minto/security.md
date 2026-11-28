# Security and privacy baseline

**Purpose:** define minimum controls for authentication, role boundaries, PII, payment handling, and operational audit.
**Audience:** engineering, QA, operations, security reviewers.
**Prerequisites:** [Architecture](architecture.md), [API contract](api-contract.md), [Deployment](deployment-and-operations.md).

## 1. Authentication and sessions

- Keep seeded passwords, fixed OTPs, development signing keys, and demo login routes Development-only; fail startup if development identity is enabled in production.
- Production OTP challenges must be hashed, short-lived, single-use, attempt-limited, and rate-limited by phone and network/client signals. Avoid account enumeration in responses.
- Use short-lived JWT access tokens and rotating, revocable refresh tokens. Store refresh tokens in secure, HttpOnly, SameSite cookies where browser architecture permits; protect cookie-authenticated mutations against CSRF.
- Validate issuer, audience, signing key, lifetime, and algorithm. Rotate signing keys through managed secrets.
- Define explicit role/policy and resource ownership checks server-side. Store-scoped picker/manager access must validate both role and active store assignment.

## 2. Authorization

- Deny by default. Customer endpoints must scope orders, addresses, support messages, wallets, and ratings to the authenticated customer.
- Picker access is limited to assigned store/order and permitted picking actions; rider access to assigned delivery tasks; manager access to authorized store; admin actions require explicit privilege and audit reason.
- SignalR group membership must be authorized server-side. A client must not join an arbitrary order group by supplying an ID.
- Do not accept client `actorId`, price, inventory quantity, payment-completed state, refund approval, or role as authority.

## 3. PII and uploads

- Classify phone, precise address, location history, KYC, and payment references as sensitive. Minimize collection, redact logs, encrypt transport/storage, and define retention/deletion schedules.
- Store uploads in private object storage with short-lived signed URLs, size/type limits, malware scanning, authorization checks, and access audit. Do not store raw file bytes/base64 in business rows.
- Collect GPS only with clear purpose and consent; stop unnecessary tracking at delivery completion. Do not include full location or customer address in broadcast payloads.
- Keep secrets out of source control and build logs. Rotate exposed secrets immediately.

## 4. Payments and wallet

- Use Razorpay hosted/tokenized flows; never handle or persist raw card numbers, CVV, UPI PIN, or provider secrets in the browser/API database.
- Verify provider webhook signature against raw request bytes, deduplicate provider event IDs, and reconcile amount/currency/order against server-side records.
- Treat browser redirect/success pages as informational only. Provider-confirmed webhook or server-side verification determines payment state.
- Wallet is an immutable double-entry-style ledger; enforce idempotency and transactional balance checks. Refunds and partner settlements need maker/checker controls and reconciliation.

## 5. Abuse prevention and audit

Apply ASP.NET Core rate limits to OTP request/verify, login, checkout, coupon redemption, support, location updates, and upload endpoints. Bound payload sizes and pagination; validate inputs; use parameterized EF queries. Add idempotency to payments, orders, wallet mutations, and refunds. Emit audit entries for role changes, inventory adjustments, order overrides, refund decisions, KYC decisions, and settlement actions with actor, target, time, and reason; redact secrets and unnecessary PII.

## 6. Release gate checklist

- [ ] Development login/OTP and seed credentials unreachable in production.
- [ ] JWT and refresh rotation, revocation, and expiry tests pass.
- [ ] Authorization tests cover cross-customer, cross-store, and cross-order access.
- [ ] SignalR group authorization tested against guessed order IDs.
- [ ] Webhook signatures, replay protection, deduplication, and reconciliation tested.
- [ ] Inventory/wallet/payment mutations are idempotent under retry.
- [ ] KYC and location access is audited and retained only as required.
- [ ] Rate limits, request size limits, security headers, and CORS are production configured.
- [ ] Secrets are managed outside repository/config artifacts; backup access is restricted.

## Next steps

- [API contract](api-contract.md) · [Deployment and operations](deployment-and-operations.md) · [Testing](testing.md)
