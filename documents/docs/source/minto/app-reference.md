# Five application reference

**Purpose:** specify purpose, role, responsibilities, and backend/data boundaries for each target React application.
**Audience:** frontend engineers, product designers, QA, operations.
**Prerequisites:** [Modules and apps](modules-and-apps.md), [API contract](api-contract.md), [UI standards](ui-standards.md).

> Each app is a React + Vite + TypeScript responsive web app/PWA. No Flutter or React Native is part of this architecture. Current checkout has one `frontend/apps/minto` app; splitting it into five independent app entry points is planned.

## Customer PWA

**Purpose:** let a customer discover and order grocery items from a serviceable store. **Responsibilities:** OTP onboarding, location/address, browse/search, stock/price, cart/coupons/fees, checkout/payment/slot, SignalR order tracking, history/reorder, support, ratings, wallet/referrals and push preferences. **API/data:** Customer policy; Catalog, Pricing, Cart, Orders, Payments, Wallet, Notifications; customer addresses/orders are always scoped to authenticated identity. **Next:** [Customer workflow](customer-workflow.md) · [API](api-contract.md).

## Delivery partner PWA

**Purpose:** let an approved partner safely accept and complete delivery tasks. **Responsibilities:** onboarding/KYC document upload, availability, offers/accept/reject, pickup/drop routing handoff, location sharing, delivery proof, earnings/payout history and support. **API/data:** assigned DeliveryDispatch tasks, partner profile, KYC references, location events, payout records. Never expose unassigned customer addresses or partner documents. **Next:** [Operations](operations.md) · [Security](security.md).

## Picker PWA

**Purpose:** accurately prepare store orders for handover. **Responsibilities:** store-scoped login, queue, pack list, barcode check-off, out-of-stock/replacement workflow, packaging, quality checks, bag/handover. **API/data:** only assigned store/order; Orders, Inventory, Catalog, Picking tasks and audit events. Barcode validation must be server-side. **Next:** [Operations](operations.md) · [Flows](flows.md).

## Store manager web dashboard

**Purpose:** coordinate local store fulfillment and staffing. **Responsibilities:** live order board, stock in/out and alerts, pricing within policy, picker performance, SLA/cancellations analytics, staff, store hours, local offers and partner coordination. **API/data:** store-scoped Orders, Inventory, Pricing, Users, Dispatch and Analytics. Every read and write includes server-authorized store scope. **Next:** [Operations](operations.md) · [MVP roadmap](mvp-roadmap.md).

## Admin web panel

**Purpose:** operate platform-wide configuration with strong access controls. **Responsibilities:** multi-store/zone management, user lifecycle, catalog/SKU/images, order supervision, refund/dispute review, campaign/banner/notification management, analytics, settlement and RBAC. **API/data:** privileged Admin, Users, Catalog, Payments/Wallet, Analytics and Audit interfaces. High-risk actions require reason, actor attribution, and maker-checker where appropriate. **Next:** [Security](security.md) · [Operations runbook](operations-runbook.md).

## Shared frontend packages (target)

Share API types/client, design tokens and accessible UI primitives, form/validation helpers, telemetry, and test utilities. Do not share role authorization assumptions as client-side enforcement; server authorization remains mandatory. Keep app-specific routes, environment config, service worker scope, deployment origin, and feature permissions separate.

## Next steps

- [Architecture](architecture.md) · [Module reference](module-reference.md) · [Testing](testing.md) · [Contributing](contributing.md)
