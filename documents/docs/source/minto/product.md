# Minto product specification

Version: MVP 1 / 27 November 2026. Implementation evidence lives in [requirements status](../../../../docs/requirements-status.md). This is a local pilot specification, not a production-readiness certificate.

## Product promise

Customers order groceries from a local catalogue. Store staff verify and pack those orders; riders accept assignments, verify pickup and record delivery. Operations staff maintain stock, staff and service requests. Every business action must have a persisted result or an explicit failure.

## People and permissions

| Role | Primary work | Ownership boundary |
|---|---|---|
| Customer | Shop, checkout, manage addresses, inspect orders, request help/refunds, rate deliveries | Own cart, orders, addresses and requests only |
| Picker | Claim orders, verify each line, record packing quality, prepare handover, manage availability | Assigned orders; unassigned work can be claimed |
| Rider | Accept assignment, verify pickup, share location, submit delivery proof, report issues | Assigned deliveries; ready unassigned work can be claimed |
| Manager | Catalogue, stores, supply, staffing and reports | Management endpoints explicitly authorize Manager |
| Admin | Operations overview, staff access/KYC review, complaints/refunds, audit and exports | Administrative endpoints explicitly authorize Admin |

## Requirement catalogue

| ID | Requirement | Pilot scope |
|---|---|---|
| REQ-SEC-01 | Authenticate users | Seeded development login; production identity is a separate release gate |
| REQ-SEC-02 | Enforce role permissions | Server checks; UI hides irrelevant workspaces |
| REQ-SEC-03 | Enforce record ownership | Customers cannot read another customer's order; staff cannot mutate another assignee's order |
| REQ-CAT-01 | Browse catalogue | Search, categories, current prices and active products |
| REQ-CART-01 | Persist cart | API quantities; failed writes retain last confirmed state |
| REQ-ORD-01 | Place order | COD, server total, inventory reservation, customer-scoped idempotency |
| REQ-ORD-02 | Advance workflow | Exact state machine, assignment, barcode, quality, pickup and proof checks |
| REQ-ORD-03 | Cancel order | Placed/Picking only; restore reservation |
| REQ-PICK-01 | Work queue | Claim and resume assigned fulfilment work |
| REQ-PICK-02 | Verify items | Correct barcode and quantity; persisted picked quantity |
| REQ-PICK-03 | Propose replacement | Customer review record; stock/price substitution completion is not yet certified |
| REQ-PICK-04 | Quality control | Explicit freshness, damage and packing confirmations |
| REQ-PICK-05 | Handover | Pickup code and assigned rider; persisted handover record |
| REQ-RIDER-01 | Manage assignment | Assigned → Accepted → OutForDelivery |
| REQ-RIDER-02 | Verify pickup | Required pickup OTP |
| REQ-RIDER-03 | Verify delivery | Customer delivery OTP proof; online-payment completion guard |
| REQ-RIDER-04 | Reconcile COD | Existing settlement API; order-linked cash reconciliation remains a release gap |
| REQ-CARE-01 | Support | Persisted customer messages and operations visibility; no live agent promise |
| REQ-CARE-02 | Refunds | Customer request and operations review; no simulated bank transfer |
| REQ-CARE-03 | Ratings | Customer's delivered order and its assigned rider |
| REQ-CARE-04 | Recurring essentials | Saved planning request only; no automatic order/payment scheduler |
| REQ-OPS-01 | Inventory | Active products, prices, stock and alerts |
| REQ-OPS-02 | Store/supply operations | Branches, suppliers, purchase-order and transfer records |
| REQ-OPS-03 | Staff availability | Persisted picker shift/rider availability |
| REQ-OPS-04 | Audit/reporting | API summaries, admin audit/login history and export |

## Shared rules

- Never convert a failed API request into a successful order, delivery, payment or stock mutation.
- UI totals use backend catalogue/cart values. Only the server establishes an order total.
- Credentials, payment capture, production OTP, identity verification and payout success cannot be inferred from a development simulation.
- Unsupported services must say what is unavailable; remove decorative controls that appear to perform financial or verification work.
- Changes to scope update the coverage matrix, acceptance script and implementation-status document together.

## Glossary

**Reservation:** stock held by a placed order. **Picking:** checking ordered products in the store. **Quality check:** explicit packing confirmations. **Pickup code:** store-to-rider verification. **Delivery code:** customer-to-rider verification. **Refund approval:** an operations decision, distinct from money transferred. **Recurring request:** a preference recorded for planning, distinct from an automatically placed order.
