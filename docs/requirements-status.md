# Minto requirements audit

Status meanings: **Implemented** means a persisted API and client path exists; **Partial** means some API/UI exists but a production integration or remaining screen wiring is needed; **Pending** means the capability is not yet complete.

## Customer wallet and referrals update — 15 December 2026

- Customer wallet UI now shows the persisted balance and ledger, supports checkout balance application, and starts Stripe Checkout top-ups (₹100–₹10,000). Credits are added only from a signature-verified `payment_intent.succeeded` webhook; top-up IDs are idempotent through the unique wallet-entry request ID. Wallet-funded zero-balance orders are marked paid, while partial wallet use is supported with COD. Partial wallet plus Stripe is blocked to avoid consuming funds before an online payment that may be cancelled.
- Referral UI now shares/copies customer codes, accepts a code before the first order, and displays claim/reward history. Existing delivery transition logic credits the configured referral reward to both participants after an eligible first delivered order.
- Stripe secret, checkout return URL, webhook secret, and delivery of `payment_intent.succeeded` events must be configured for wallet top-ups. No wallet credit is shown as paid before the signed webhook arrives. Code was not build-verified in this environment because frontend dependency installation could not reach the package registry; production database migration readiness remains a separate blocker noted below.

## Customer reorder, support, and notifications update — 15 December 2026

- Reorder now adds each still-listed item in one cart update, merging current quantities and capping additions at the selected store's available stock. Items removed from the catalogue are skipped with a customer-visible notice.
- Customer support now supports categorized, optionally order-linked requests and threaded customer/agent replies. The admin panel has a customer conversation inbox and reply action; complaint resolution and refund review remain in their separate workspace. Agent replies create persisted customer notifications.
- Customer notifications now have an unread count, read action, 15-second inbox polling while the account area is open, optional browser alerts while that area is open, and service-worker handling for compatible Web Push payloads. A Web Push sender and VAPID/provider configuration are still required for background delivery while the app is closed.
- UI and endpoint changes were source-reviewed, but the app builds could not be verified here because dependency installation was blocked by package-registry connectivity.

## Verification update — 29 November 2026

### Rider gigs, offers, and delivery confirmation (images 29–32)

- Added rider-authenticated endpoints for live gig slots, the rider's own bookings, booking/cancellation, and active offers. Development seed data provides upcoming slots and two offers; these demo defaults are not an employer dispatch/offer-management system, and production startup still requires migrations/seed configuration.
- Gig All/Open/Booked filters display API-backed records. Riders can book selected slots and cancel their own bookings; the server rejects duplicate and overlapping bookings. Offer cards and No Lockin Special detail navigate from API offer records. Offer fulfilment/reward calculations and operator-managed offer configuration are not implemented.
- The delivery action is a pointer/touch slider labelled “Order delivered”; it is enabled only after the existing address confirmation and delivery OTP are entered. The delivery still uses the existing server transition, assigned-rider, payment, and delivery-proof checks; sliding itself does not bypass those validations.
- Verification: frontend production build passed; backend suite passed (28 tests), including rider scope, duplicate/overlap booking conflicts, and offer listing. `git diff --check` passed.

## Verification update — 28 November 2026

### Rider finance screens (images 17–28)

- Rider-scoped finance API provides COD collections, submitted settlements, performance snapshots, open stores, Monday-start week ranges, and setup flags. Cash limit resets weekly and increases with recorded earnings; outstanding COD decreases only when a settlement is submitted.
- Pocket, statement, payout-breakdown, tips and available-cash-limit views use actual available records; unsupported wallet, payout, deduction and tip records are labelled unavailable/empty, never fabricated.
- Available cash-limit is shown as a home sheet and pocket action. Weekly statement selector uses API dates. Pocket ledger includes recorded COD collection, trip-performance snapshots and cash handovers; deduction/tip statements have explicit honest empty states.
- Store cash handover supports camera QR scanning with `@zxing/browser`, validates scanned store IDs against open Minto stores, captures amount, and submits a server-validated settlement for Admin/Manager reconciliation. Settlement amount must equal outstanding COD cash, store must be open, rider ownership enforced, and overage/repeat reconciliation is rejected. This records cash handover only; it does not move funds into a wallet.
- Backend build and tests passed; frontend production build passed. QR scanning needs a browser secure context/camera permission and store QR payload in the `minto-store:<storeId>` or `{ "type":"store-deposit", "storeId":"..." }` format.
- Real UPI/card/Airtel top-ups, rider withdrawals, payout execution/history, and tips/deductions ledger remain incomplete without provider integration. A production finance provider and credentials/configuration are not available in this workspace.

## Verification update — 27 November 2026

The four-phase implementation request is **not complete**. The older inventory below describes available contracts, not certification that every screen or production path works. This audit found local-success fallbacks and authorization gaps despite earlier implementation claims.

### Implemented in this cycle

- Production API startup now fails closed unless PostgreSQL, explicit authentication configuration, and restricted HTTPS CORS origins are supplied. Keycloak metadata requires HTTPS outside Development; the default development JWT key is local-only. Seeded password/OTP endpoints are disabled outside Development; startup does not seed demo records or call `EnsureCreated` in production and requires migrations instead. Configuration guard tests cover missing settings, insecure authorities/origins and valid production settings. This is hardening groundwork, not production readiness: no EF migrations or production identity flow are present, so production startup remains deliberately blocked.

- Customer catalogue, cart and order history initialize from authenticated API responses instead of browser-cached/sample business records. Failed cart/wishlist mutations preserve the last confirmed state and display an error. Account loading has a visible loading/error state and refresh control.
- Failed checkout no longer constructs a `LOCAL-*` Placed order or clears the cart. Retries within the mounted checkout use the same idempotency key and request payload. Checkout exposes COD only until a payment provider is connected; unsupported checkout surcharges/extras were removed from the payable total and controls.
- Customer order history exposes cancellation for Placed/Picking orders through the existing cancellation API.
- Manager product save/delete failures no longer report local success or remove records from the screen.
- Admin dashboard orders, people, inventory, complaints, notifications and report totals use API records, including empty results. Refresh performs real requests. Failed KYC approval, rider status, stock and complaint actions retain their previous displayed state. Secondary order-detail, picker-detail and add-inventory actions still require work.
- Picker queue starts empty instead of showing sample orders. Failed shift booking no longer reports success. Other picker profile/shift/workflow sample UI remains partial.
- Rider delivery-order list and detail actions call the transition API for assignment, acceptance, verified pickup and delivery. Delivery submits customer OTP proof before requesting Delivered. The scanner and wallet screens explain unavailable integrations instead of simulating scans or money movement. Other rider earnings/finance/onboarding screens remain partial.
- Removed the customer-accessible generic transition route. Operational routes enforce role restrictions; transition handlers enforce staff ownership, initial assignment, required pickup codes, delivery proof and online-payment confirmation.
- Picker queues include Picked/Packed; rider queues include OutForDelivery. Staff queues exclude orders assigned to other staff; admins retain queue visibility.
- Checkout idempotency lookup and the EF unique index are scoped to customer plus key. All order lines are validated before stock is mutated; inactive products are rejected and duplicate product quantities are aggregated. Inventory version is advanced during reservation.
- Domain request errors return HTTP 400/403/404/409 rather than unhandled 500 responses.
- Added HTTP integration tests with `WebApplicationFactory`. Updated Microsoft.OpenApi to 2.7.5 to resolve the NuGet-reported vulnerability; Swagger generation has a compatibility test.

### Verification performed

- Backend build succeeded with **0 warnings, 0 errors** using an isolated temporary output directory (the default output is locked by already-running local API processes); final backend suite: **24 passed, 0 failed**. Includes existing HTTP Customer → Picker → Rider → Delivered, role rejection, staff ownership, invalid transitions, pickup verification, delivery proof, unpaid online delivery rejection, queue visibility, idempotent retry, customer-scoped keys and inventory invariants, plus production configuration and migration-gate tests.
- Frontend production build succeeded (`npm run build`, Vite 8.3.2).
- Browser checks against local Development API: customer login, API catalogue/cart, COD checkout, cancellation, visible cart-update failure with the API stopped; admin empty dashboard, persisted rider list/report totals and manager catalogue/branches.
- The complete role workflow was exercised through HTTP tests, **not** a full browser automation suite. Rider changes and picker failure paths are build-verified, not fully browser-verified. Mobile/desktop breakpoint coverage remains incomplete.
- Tests use EF InMemory. They do not establish PostgreSQL transactional/concurrency behavior or durability across process restarts.

### Highest-priority remaining internal work

- Production hardening groundwork added: development login/OTP blocked outside Development; JWT/database fallbacks removed; CORS restricted; Keycloak HTTPS enforced; production startup requires migrations and does not seed demo records. Still **do not deploy**: no reviewed EF migrations or production identity login flow exist, and deployment secrets/provider settings are not provisioned.
- Add and validate PostgreSQL migrations, including the changed customer/idempotency composite unique index, before using an existing relational database. Testcontainers and concurrent checkout/assignment tests remain pending.
- Finish picker persisted store/shift/profile/performance/checklist/quality/handover screens; remove the separate sample workflow panel and inferred barcode/quality confirmations.
- Finish rider onboarding verification, real KYC documents, earnings/finance screens, availability errors, COD collection reconciliation and routing/call/chat contracts. Some remaining screens still contain sample values.
- Finish customer address persistence/error handling, per-order rating selection, explicit replacement/refund/support/subscription screens and payment-record deduplication. Retry keys currently do not survive a page reload.
- Finish admin order detail, picker performance, real inventory-create navigation and comprehensive loading/empty/error states; define authorized manager audit visibility and implement its detail UI.
- Add repeatable browser E2E tests, responsive/accessibility verification and production deployment checks. Full four-phase completion is not claimed.

## Implemented or substantially implemented

- Picker queue, order transitions, persisted item checklist, barcode mismatch rejection, persisted quality check on completion, priority/deadline/order assignment fields.
- Picker store selection and online/offline shift availability now resolve against the persisted store API; development data includes a real store branch and rider profile for end-to-end testing.
- Out-of-stock replacement proposal, customer approval, replacement history, complaints and refund approval APIs.
- Quality checks, delivery proof photo/OTP contract, pickup OTP, handover signature/timestamp contract.
- Admin summary/dashboard, order timeline, GPS location persistence, KYC submission/review, inventory CRUD and low-stock/expiry alerts.
- Staff shifts/attendance, cash settlement, reports, coupons, loyalty, push subscription persistence, stores, suppliers, purchase orders, stock transfers.
- Role authorization, audit records, login history, approval/leave history, notifications/broadcasts, data export endpoints.
- Customer ownership and role checks are enforced for payments, complaints, refunds, ratings, product reviews, replacement visibility, picker quality/checklist/handover, and rider/picker order timelines.
- Customer catalogue/cart/checkout/order history API integration, payment-record persistence after server checkout, active-order tracking polling, persisted wishlist, address selection, replacement approval, refund requests, and delivery ratings.
- Mobile OTP request/verify flow for seeded development accounts, including frontend login mode.

## Partial

- Picker profile, store selection, shift controls, performance dashboard, quality/handover screens: backend contracts exist but some screens still use local sample state.
- Admin people, support, inventory, reports and live-order screens: summary, live order list, rider list, complaints, notifications and low-stock data are API-backed; some secondary list/actions still use sample UI defaults when the API has no records.
- Rider queue, online/offline state from both rider entry points, browser GPS, KYC submission, delivery proof, COD settlement, persisted rain/safety issue reporting, and SOS issue reporting are API-backed; real QR/camera, routing, wallet/payout, call/chat and document verification need client/provider integration.
- Customer tracking polling, payment persistence, catalogue/cart/checkout/order history, replacement/refund APIs, addresses, reviews, subscriptions, support and cancellation APIs exist; replacement/refund approval controls and several customer controls are not yet fully wired to their screens.
- Manager catalogue/stock is API-backed and now surfaces low-stock/expiry alerts; the live Store Operations panel binds branches, store open/close, suppliers, purchase orders, stock transfers, shifts, attendance actions and reports. Audit-detail UI remains follow-up work.

## Pending external integrations

- SMS/WhatsApp OTP provider for production delivery of codes.
- Payment gateway and wallet/payout provider.
- Maps/routing provider and production geolocation policies.
- Native camera/barcode/QR scanning and object storage for photos/signatures.
- Push delivery provider (FCM/APNs/Web Push worker).
- Real-time customer/rider chat and support agent service.
- Production identity/KYC/face verification provider.

The API contracts for these integrations are documented in `backend/docs/feature-api.md`; provider credentials and deployment configuration are intentionally not fabricated in development.
