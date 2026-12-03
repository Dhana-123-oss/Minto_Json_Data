# Customer panel readiness and workflow

This document compares the requested customer modules with the current Minto implementation. “Implemented” means the user flow is connected to persisted API behavior; a placeholder, static tile, or endpoint without a customer flow is marked partial or missing.

## Customer module audit

| Required module | Status | Current implementation / remaining work |
| --- | --- | --- |
| Splash screen | Implemented (MVP) | A short branded startup/loading screen is shown before the app opens. |
| Onboarding | Implemented (Development MVP) | Customer can register with full name, mobile number, optional email, then verify a mobile OTP. Registration details remain on the OTP challenge until verification; only then does the backend create the active customer account and return a customer session. Production OTP delivery and database migrations still need deployment configuration. |
| Mobile number authentication | Partial | OTP login is present for seeded Development accounts; production phone registration and OTP delivery are not configured. Password login remains available. |
| OTP verification | Partial | Challenge/verify screens and API exist, but the backend is Development-only with a fixed demo code. |
| GPS location detection | Partial | Customer can request device geolocation from the address dialog. Coordinates are checked for serviceability; reverse geocoding and saving a coordinate-backed address are not implemented. |
| Manual address selection | Partial | Address book supports add, edit, delete, default selection, and default replacement after deleting the default. Customer can switch the checkout address; addresses are not geocoded and serviceability is not enforced for manually entered addresses. |
| Serviceability verification | Partial | Authenticated API checks store opening hours and delivery radius against customer coordinates and returns the closest eligible store. Checkout does not yet require or persist that result. |
| Home screen | Implemented | Grocery home, category shortcuts, search, and featured catalogue are available. Product data is fetched from the active catalogue API. |
| Product categories and subcategories | Partial | Top-level categories now come from the active product catalogue, and category selection filters products through the backend. Nested subcategories and store-specific taxonomy are not modeled by the backend. |
| Promotional banners | Partial | Home banner is static artwork/copy; campaign content and eligibility are not managed by an API. |
| Product search | Partial | Debounced search and category filters now query the backend. Filters beyond category/name, sorting, and paging are not available. |
| Product details | Partial | A detail sheet now shows category, unit, active availability, and current catalogue price; rich descriptions, images from a product API, reviews, and variants are not provided. |
| Store-specific product availability | Missing | Serviceability returns a candidate store, but customer catalogue stock still comes from global inventory and checkout does not persist the selected store. |
| Real-time pricing | Partial | Cart responses return authoritative current prices and available quantities. Payment entry refreshes the cart and requires acknowledgement if prices, stock, quantities, or lines changed. No live price events are streamed. |
| Shopping cart | Implemented | Authenticated server cart supports load, quantity update, remove, stock check, and authoritative subtotal. |
| Coupons and offers | Partial | Customers can validate a minimum-order coupon, preview a fixed-value discount, and submit its code with checkout; order creation validates it again and discounts the persisted total. Per-customer usage limits, redemption history, campaign targeting, and wallet/loyalty stacking are not implemented. |
| Delivery and handling charges | Missing | Checkout clearly states that charges are not applied; backend order total currently sums products only. |
| Checkout | Partial | Idempotent COD order creation validates active product and inventory, reserves stock, creates an outbox event, and clears the cart transactionally. UI refreshes current cart values, blocks unavailable/over-stock quantities, and shows a dedicated receipt. No delivery slot, discount, fee, or selected store is included. |
| Address management | Partial | Add, list, edit, delete, choose-default, and default replacement on deletion are connected. Geocoding and per-address coordinates are missing. |
| UPI, card, and COD payments | Partial | COD is the only customer option. Payment records are bookkeeping states; no UPI/card provider, authorization, webhook, or capture is connected. |
| Wallet management | Missing | No customer wallet, ledger, top-up, or wallet payment flow. Rider finance screens are not a customer wallet. |
| Scheduled delivery | Missing | Subscription preferences are saved for store planning only; they do not schedule an order or reserve a slot. |
| Order confirmation | Implemented (MVP) | Successful checkout displays a confirmation receipt with order reference, timestamp, lines, total, COD method, delivery address, and link to tracking. |
| Live order tracking | Partial | Active order status is polled every 15 seconds and order detail tracking refreshes every 12 seconds. Timeline is available; no customer SignalR subscription or push is used. |
| Delivery partner tracking | Partial | Backend accepts rider coordinates; customer order details show rider assignment status and latest location timestamp with an OpenStreetMap link to the coordinates. No embedded live map or ETA is available. |
| Order history | Implemented | Customer-scoped order list and details, timeline, payment state, cancellation, refund request, and rating actions are available. |
| Reorder | Partial | “Order Again” restores previous order lines to the server cart one item at a time, skips unavailable or over-stock items, and reports partial failures. A transactional bulk reorder endpoint is still needed. |
| Cancellation and refund requests | Partial | Cancellation is allowed while Placed/Picking and releases stock; refunds are recorded for review. Provider reversal, refund idempotency, review status display, and confirmed payout are not complete. |
| Product and delivery ratings | Partial | Delivery rating and delivered-order product reviews are connected. Product review summaries are not shown in catalogue/detail views. |
| Customer support | Partial | Support requests are persisted and listed; there is no live agent channel or response thread. |
| Notifications | Partial | Order transitions create customer notifications; the panel now lists them and can mark them read. Push delivery/provider integration is not configured. |
| Referral system | Missing | A referral entity exists, but there are no customer routes or referral UI/reward rules. |
| Profile and account management | Partial | Customer can register a name, mobile number, and optional email; reach orders, addresses, wishlist, support, notifications, payments, recurring preferences; save language/appearance/notification preferences; and sign out. Editing identity/contact, privacy controls, and account closure are absent. |

## End-to-end business workflow status

| Workflow step | Status | Evidence / boundary |
| --- | --- | --- |
| Customer opens the application | Partial | App starts on sign-in and retains authenticated session state; no dedicated customer splash/onboarding. |
| Customer authenticates using OTP | Partial | Development seeded-user OTP only; production provider and registration are absent. |
| Customer selects a delivery location | Partial | Customer can add/edit/delete addresses and check GPS location; GPS coordinates are not saved onto an address. |
| Backend verifies serviceability | Partial | `GET /api/v1/features/serviceability` checks store hours and radius from GPS coordinates. Manual address geocoding and checkout enforcement are not implemented. |
| Backend identifies an eligible dark store | Partial | Serviceability returns the closest eligible open branch; the order command does not yet persist it as `StoreId`. |
| Customer browses store-specific products | Missing | Customer sees active global catalogue products, with server-side name/category filters and current stock quantity. |
| Customer adds products to the cart | Implemented | Authenticated server cart API. |
| Backend validates stock and pricing | Implemented | Cart and create-order handlers use current product/inventory data; order creation reserves stock transactionally. |
| Backend calculates charges and ETA | Missing | Total is product subtotal only; no fee or ETA calculation. Customer checkout labels delivery/handling as not applied. |
| Customer initiates checkout | Implemented (COD path) | Customer sends address, COD method, order lines, and idempotency key. |
| Backend reserves inventory | Implemented | Create-order transaction reserves each requested line and emits OrderPlaced outbox event. |
| Payment is initiated or COD is validated | Partial | COD is stored and a PendingAtDelivery payment record may be created; no provider payment initiation. |
| Backend verifies payment where applicable | Missing | Payment provider/webhook verification is absent. |
| Order is confirmed | Implemented | Persisted order response is shown on a receipt-style confirmation screen, then in order history. |
| Store manager receives the order | Partial | Order enters persisted queues; no notification/dispatch to a selected store is wired end to end. |
| Picker receives a picking assignment | Partial | Picker can claim an unassigned order; automatic assignment is not present. |
| Picker scans and verifies products | Implemented | Picker checklist and barcode/quantity verification endpoint are available. |
| Picker packs the order | Implemented | Quality checks gate ReadyForPickup. |
| Backend assigns an eligible delivery partner | Missing | Assignment is manual/self-claim; no eligibility/ranking/automatic dispatch service. |
| Partner accepts the assignment | Partial | Rider can claim/advance an assigned queue order; automated offer/timeout is absent. |
| Partner reaches the store | Partial | Rider workflow can open navigation, but no arrival/geofence event is validated by backend. |
| Package handover is verified | Implemented (MVP) | Handover endpoint records rider and pickup OTP; staff flow exposes confirmation. |
| Partner collects the package | Implemented (MVP) | State transitions require pickup verification before OutForDelivery. |
| Customer receives live tracking updates | Partial | Status event is sent by SignalR and stored as notification; customer polls REST every 15 seconds and has no push delivery. |
| Partner reaches the customer | Partial | Rider can view address/navigation; no geofence arrival confirmation. |
| Delivery verification is completed | Implemented (MVP) | Delivery proof plus customer OTP is required before Delivered. |
| Order is marked delivered | Implemented | Valid transition persists Delivered; COD is then marked complete. |
| Partner earnings are recorded | Partial | Finance is derived from delivered/COD orders; no actual earnings ledger or payout-provider record. |
| Customer submits a rating | Implemented for delivery | Customer rating API checks ownership, Delivered status, and assigned rider. |
| Financial reconciliation and settlement are performed | Partial | Admin/manager can reconcile rider COD cash settlements; payment-provider reconciliation and customer refunds are not implemented. |

## Verified MVP customer sequence

1. A new customer submits their name, mobile number, and optional email. Development OTP is simulated with a fixed code; successful verification creates the customer profile and returns a customer session. Existing seeded users can still sign in. Production OTP must use a provider and must not use the Development code.
2. Customer can select or enter an address. GPS can be checked against store radius/hours; checkout still sends address text only and does not enforce or persist the selected branch.
3. Customer browses active catalogue categories, searches by name/category, and adds available quantities. Cart mutations return authoritative price and stock values.
4. Customer checks out with COD and may apply a valid fixed-value coupon. The server validates coupon eligibility again and applies the discount to the persisted total; the client reuses an idempotency key for retries of the same payload.
5. The API validates line quantities, product activity, and stock; reserves inventory; persists the order and outbox message; and clears the cart only after save.
6. Picker claims the order, verifies each item, records packing quality, and moves it to ReadyForPickup.
7. Rider claims/accepts the order through the rider queue, verifies store handover with the pickup code, and moves it OutForDelivery.
8. Customer can inspect status/timeline. The UI polls status and location for an active order; order details show the latest coordinate timestamp and offer a map link. Embedded map and ETA are not implemented.
9. Rider submits delivery proof and the customer OTP. API marks Delivered and COD complete, emits the status event, and creates an in-app notification.
10. Customer can submit a delivery rating. Rider COD amounts can be reconciled by an admin/manager; payment/refund-provider settlement is outside the current MVP.

## Gaps required before calling the requested scope complete

1. Customer activation: production OTP delivery/provider configuration and production database migrations. Development registration and OTP verified account activation are implemented.
2. Location and fulfilment: reverse geocoding, saving GPS coordinates, enforcing serviceability at checkout, persisting the eligible dark store, store-scoped catalogue/inventory, fee/ETA calculation, and scheduled slots.
3. Commerce: campaign-backed banners, nested category taxonomy, rich product descriptions/variants/review summaries, coupon redemption limits/history, and transactional bulk reorder.
4. Payments and finance: UPI/card provider and webhooks, customer wallet/ledger, idempotent provider refunds, partner earnings ledger, and settlement reconciliation.
5. Delivery experience: customer SignalR/push delivery, embedded rider map/ETA, and automatic delivery partner assignment/arrival automation.
6. Account and retention: editable account identity/privacy controls, referral reward rules/UI, and support response conversation handling. Address CRUD/default selection, product review submission, and delivery rating submission are implemented in the MVP.

Do not present GPS serviceability as checkout approval: the check currently reports a candidate store but does not bind the order to it. Keep UPI/card, wallet balances, coupon savings, scheduled delivery, and delivery fees unavailable until their rules, persistence, and integration behavior are authoritative.

## Existing API references

- Catalogue: `GET /api/v1/commerce/products`
- Cart: `GET /api/v1/commerce/cart`, `PUT /api/v1/commerce/cart/items/{productId}`, `DELETE /api/v1/commerce/cart/items/{productId}`
- Order: `POST /api/v1/commerce/orders` with `Idempotency-Key`; `GET /api/v1/commerce/orders` and `GET /api/v1/commerce/orders/{id}`
- Customer registration/authentication: `POST /api/v1/identity/customer/onboarding/otp` collects a pending customer profile and starts mobile verification; `POST /api/v1/identity/otp/verify` activates the verified account and returns the customer session. Both OTP routes currently operate only in Development until an OTP provider is configured.
- Customer features: addresses (`GET/POST/PUT/DELETE`), serviceability check (`GET /api/v1/features/serviceability?latitude=…&longitude=…`), wishlist, support, subscriptions, notifications, timeline/tracking, cancellation, refunds, payment records, product reviews, and rider ratings under `/api/v1/features`
- Operations: picker and rider queues and transitions under `/api/v1/operations`

See the [API contract](api-contract.md), [end-to-end flows](flows.md), and [operations workflow](operations.md) for endpoint and state details.
