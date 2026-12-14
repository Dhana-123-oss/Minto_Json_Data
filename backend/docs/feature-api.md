# Feature API

## Central Admin media, cancellation, wallet, and referral operations

All admin routes below require an Admin-role bearer token. Image assets are referenced by HTTPS URL; binaries are not uploaded because this deployment has no configured object-storage provider.

| Method | Route | Purpose |
| --- | --- | --- |
| GET / POST | `/api/v1/admin/central/products/{productId}/images` | List or add product image URL, alt text, and display order |
| PUT / DELETE | `/api/v1/admin/central/product-images/{id}` | Edit or remove a product image |
| GET / POST | `/api/v1/admin/central/banners` | List or create a scheduled banner |
| PUT / DELETE | `/api/v1/admin/central/banners/{id}` | Edit, activate/pause, or remove a banner |
| GET | `/api/v1/admin/central/public/banners?placement=home` | Public active banners for the requested placement |
| GET / POST | `/api/v1/admin/central/cancellations` | List eligible pending orders or cancel one with a reason |
| GET | `/api/v1/admin/central/wallets` | List all customer wallets, including zero balances |
| GET | `/api/v1/admin/central/wallets/{customerId}/entries` | Read the ledger |
| POST | `/api/v1/admin/central/wallets/{customerId}/adjustments` | Post an audited credit/debit adjustment |
| GET | `/api/v1/admin/central/referrals` | List referral codes and claims |
| POST | `/api/v1/admin/central/referrals/{id}/status` | Activate or disable a referral code |
| POST | `/api/v1/admin/central/referrals/{id}/reject` | Reject an unawarded referral claim with a reason |

Admin cancellation restores reserved stock and any wallet amount applied at checkout. A completed Stripe payment creates a pending refund record. Refund approval calls Stripe against the order's verified PaymentIntent; provider ID/status, idempotent retry tokens, and signed webhook updates are persisted. Wallet adjustments require a reason and unique request ID, cannot debit below zero, and are written to both the wallet ledger and audit log. A rejected referral cannot later earn an automatic first-delivery reward.

Product image upload: `POST /api/v1/admin/central/products/{productId}/images/upload` accepts multipart form fields `file`, `altText`, and `sortOrder`. JPEG, PNG, and WebP files up to 10 MB are stored in configured S3 storage and published using `Media:PublicBaseUrl`; deleting an uploaded image removes its object. Admin image listing and legacy HTTPS URL management remain available.

Stripe checkout: authenticated customers create an order with `paymentMethod: "Stripe"`, then call `POST /api/v1/features/payments/stripe-checkout` with `{ "orderId": "..." }`. The response contains a Stripe-hosted Checkout URL. On return, call `POST /api/v1/features/payments/stripe-complete` with `{ "orderId": "...", "checkoutSessionId": "cs_..." }`; the server verifies paid status, order metadata, INR currency, and exact amount. Signed webhooks at `POST /api/v1/webhooks/stripe` also update payment, refund, and connected-account payout state.

Stripe refund approval is `POST /api/v1/features/refunds/{id}/review` with `{ "approved": true }`. The admin payout execution route is `POST /api/v1/admin/central/payouts/{id}/execute`; payout `PayeeId` must be the Stripe Connect account ID for the payee. `GET /api/v1/features/refunds` and `/api/v1/admin/central/payouts` expose provider status/history.

## Administrator MFA sign-in

`GET /api/v1/identity/admin-auth-config` returns public OIDC settings. Production requires Keycloak HTTPS authority, API audience, a public admin client ID, HTTPS redirect URI, and `AdminMfa:RequiredAcr`. The browser uses authorization code + PKCE S256 and validates the ID token signature, state, nonce, issuer, audience, expiry, and MFA ACR. The API independently requires the exact ACR on Admin access tokens. The Keycloak realm must enforce the required MFA flow and emit the configured claim; startup fails closed without this configuration.

The feature routes live under `/api/v1/features` and require a bearer token from `/api/v1/identity/login`.

They persist operational state for picking checklists and barcode verification, substitutions and approvals, quality checks, pickup handover, delivery proof and GPS locations, KYC review, inventory alerts, complaints/refunds, shifts/attendance, cash settlement, reports, coupons/loyalty, push subscriptions, addresses, wishlist items, reviews, subscriptions, support messages, payments/cancellation, stores, suppliers, purchase orders, stock transfers, rider issues, audit and login history.

They also expose order timelines and assignment/deadline updates, dashboard pending/delayed metrics, user and broadcast notifications, staff/store assignments, leave approval, performance snapshots, and admin exports for orders, refunds, audit, and reports.

Store-management read routes include `GET /features/stores`, `GET /features/suppliers`, `GET /features/purchase-orders`, and `GET /features/stock-transfers`; they require the Admin or Manager role. Workforce read routes include `GET /features/riders` for Admin/Manager rider records and `GET /features/staff/assignments` plus `GET /features/performance/{staffId}` for managed staff. Admin rider suspension uses `POST /features/riders/{id}/status` with `{ "suspended": true|false }`; suspended riders are prevented from going online.

Stripe and S3 integrations are implemented for card checkout/refunds/connected-account payouts and product images. Production still requires live Stripe and Connect configuration, webhook secrets, Keycloak realm/client enrollment, AWS bucket/CDN/IAM provisioning, a maps provider, push provider, OTP/SMS provider, and an actual barcode/camera client.
