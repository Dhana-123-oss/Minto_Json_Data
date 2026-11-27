# MVP 1 — connected grocery pilot

## Outcome and release boundary

A locally runnable grocery pilot with five roles, API-backed commerce, verified picking and delivery, customer service records and store management. This milestone does not claim production payment, identity, routing, payouts or unattended recurring deliveries. Read [MVP 2](mvp2.md) for those gates.

## Prerequisites

- .NET 10 SDK, Node.js and frontend dependencies installed.
- Start the API in Development on localhost:5080 and web preview on localhost:5173.
- Use the seeded development accounts documented in the repository README. Do not use real customer data in the InMemory pilot.
- Development data disappears when the API process restarts. PostgreSQL and migration verification are required before a durable pilot rollout.

## Customer screens

| Screen / navigation | Controls and result | Validation / failure |
|---|---|---|
| Home / categories | Search and category selection filter live products; Add updates the API cart; heart saves wishlist | Loading/error state; no sample catalogue fallback |
| Cart | Quantity controls save server cart; change address opens address form | Failed mutation keeps confirmed cart; no unsupported fees |
| Checkout | Place COD order reserves stock, creates order and clears server cart | Address required; positive quantities; stock validation; same mounted retry key |
| Profile → Your orders | View order opens details, activity, amount, replacement/refund history | Only owned orders; empty history explained |
| Order details | Cancel eligible order; approve/reject replacement; request refund; rate delivered order | Server state/ownership guard; positive bounded refund amount; rating 1–5 |
| Out-for-delivery order details | Customer sees delivery code | Share only at doorstep; staff details omit customer delivery code |
| Profile → Address book | Add full address; choose saved address for checkout | Label and address required; API write must succeed |
| Profile → Help & support | Select order, send message, read request history | Own order only; nonblank message; no live-chat claim |
| Essentials | Save product/quantity/frequency/date planning request | Future date and valid quantity; not an automatic subscription engine |

## Picker screens

| Screen / control | Does | Then | Needs |
|---|---|---|---|
| Orders / claim | Assigns picker and moves Placed to Picking | Item verification becomes available | Unassigned or own order |
| Item / verify | Submits entered barcode and ordered quantity | Persisted verified count refreshes | Matching barcode; Picking state |
| Replacement | Selects ordered line and alternative product, records reason | Customer sees proposal | Assigned picker; customer review still required |
| Mark Picked | Advances picking completion | Packing controls available | All lines verified |
| Quality / save | Records freshness, undamaged items and complete packing | Record reloads from API | Explicit confirmations |
| Mark Ready for Pickup | Makes order available to rider | Pickup code displayed | Passed quality record |
| Handover | Records pickup code and assigned rider | Handover record shown | Rider assigned |
| Availability | Select store and start/finish shift | Persisted shift history | Store selected |

Development barcodes currently use the product GUID without hyphens. They are exposed by the checklist API for test fixtures; production product-barcode master data and scanners remain an integration task. The UI requires entered codes and does not infer verification from ticking a sample item.

## Rider screens

| Screen / control | Result | Guard |
|---|---|---|
| Orders / accept assignment | ReadyForPickup → Assigned | Available order |
| Mark Accepted | Rider commits to delivery | Assigned rider |
| Pickup code / OutForDelivery | Pickup is verified | Correct code |
| Share current location | Current browser location posted for order | Explicit click, browser permission, assigned order |
| Customer code / Delivered | Proof submitted, then transition requested | Correct code and payment guard |
| Availability | Online/offline saved | Suspended riders cannot go online |
| Profile / identity reference | Reference submitted for manual review | Provider reference; not a face-verification simulation |
| Profile / safety issue | Issue persisted for operations | Nonblank issue; no emergency-response SLA claim |

## Operations screens

Admin overview, orders, people, inventory, complaints and reports read API data. Product management and Store Operations support existing product/store/supplier/purchase/transfer/shift APIs. Administrative secondary actions and manager-specific audit visibility still need completion; see coverage. Finance numbers must never fall back to sample reports.

## Acceptance scripts

### A1 — complete order lifecycle

1. Customer adds an in-stock product and places a COD order with a delivery address.
2. Picker claims the order. Attempting Picked before verification must fail.
3. Enter a wrong barcode: reject without changing picked quantity. Enter the correct barcode for every line.
4. Advance Picked and Packed. ReadyForPickup without quality must fail. Save all quality checks, then advance.
5. Rider assigns and accepts. Incorrect pickup code must fail; correct code advances OutForDelivery.
6. Customer opens own order and reads delivery code. Rider enters it and submits delivery.
7. Verify Delivered, the order timeline, assigned actor IDs and persisted proof. Repeated Delivered must fail.

Evidence: `OrderApiTests.Customer_picker_rider_delivery_requires_correct_sequence_pickup_and_proof`. This is an HTTP integration test, not complete browser automation.

### A2 — ownership and retry

Repeat checkout using the same customer/key: one order and one reservation. Another customer using the same key must receive a different order. A different picker/rider must not change the assigned order. A customer cannot retrieve another customer's detail or attach support to it.

### A3 — network failure

Stop the Development API after loading the customer screen. Attempt cart mutation: show error, preserve confirmed cart. Failed checkout must not clear cart or invent a local order. Restart, refresh and verify server records.

### A4 — customer service

Save a full address, reload, select it for checkout. Send a support request linked to an owned order; reload history. Request a refund no greater than the order total; inspect its pending status. Submit a rating only after delivery. Save a future recurring planning request and verify it reappears without claiming an order was scheduled automatically.

## Definition of done

Every in-scope screen has server persistence, validation, loading/empty/error handling, authorized access and evidence. Build success alone does not establish functional completion. Full MVP acceptance remains open until all release gaps in coverage are resolved and browser/mobile scenarios pass.
