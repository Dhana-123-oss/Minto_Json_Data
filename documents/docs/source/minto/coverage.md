# MVP coverage and evidence

This matrix separates implementation from verification. [Current status](../../../../docs/requirements-status.md) remains the authoritative release record.

| Requirement | Screen | API / code | Evidence | Status / gap |
|---|---|---|---|---|
| REQ-SEC-03 | All workspaces | GetOrder, details, transition ownership | OrderApiTests ownership tests | HTTP verified; broader endpoint audit still required |
| REQ-CAT-01 / CART-01 | Customer home/cart | commerce/products, commerce/cart | CartMutationTests; prior browser check | Implemented; latest visual QA tracked in status |
| REQ-ORD-01 | COD checkout | CreateOrderHandler | OrderCreationTests | Implemented; relational concurrency pending |
| REQ-ORD-02 | Staff order detail | TransitionOrderHandler | Complete lifecycle HTTP test | Implemented; full browser automation pending |
| REQ-PICK-02 | Item verification | picking-checklist, pick-items | Persisted checklist + wrong-barcode tests | Implemented; production barcode master pending |
| REQ-PICK-03 | Replacement proposal/review | replacements endpoints | UI build | Partial: substitution stock/price effects not certified |
| REQ-PICK-04 | Quality checks | quality-check + transition guard | Lifecycle HTTP test | Implemented |
| REQ-PICK-05 | Handover card | handover | UI build | Requires full browser handoff verification |
| REQ-RIDER-02/03 | Pickup/delivery | transition, delivery-proof | Lifecycle and unpaid-delivery HTTP tests | Implemented; native camera pending |
| REQ-RIDER-04 | COD | settlements API | Existing persistence tests | Partial: order-linked reconciliation |
| REQ-CARE-01 | Support form/history | support | Ownership HTTP test | Implemented recording; live agent service pending |
| REQ-CARE-02 | Order refund request | refunds | Amount-validation HTTP test | Request/review records; provider payout pending |
| REQ-CARE-03 | Delivered order rating | rider-ratings | UI build, server state guard | Browser verification pending |
| REQ-CARE-04 | Recurring essentials | subscriptions | Invalid-input HTTP test | Planning only; scheduler pending |
| REQ-OPS-01/02 | Product/Store Operations | catalogue/stores/supply APIs | Prior browser check | Existing paths retained; full scenario coverage pending |
| REQ-OPS-03 | Availability/history | workspace, shifts, availability | UI build | Connected; browser verification pending |
| REQ-OPS-04 | Admin audit/reports | audit, login-history, reports, export | Prior browser check | Manager audit and secondary actions incomplete |
| REQ-DATA-01 | Deployment | EF model / PostgreSQL | InMemory suite only | Pending migration/Testcontainers/restore verification |

## Known release gaps

No production-complete claim until replacement fulfillment, cash ledger, manager audit scope, remaining administrative secondary actions, production configuration, relational migration tests and complete browser/accessibility acceptance are resolved. External provider integrations need real credentials and sandbox tests. The documentation deliberately does not mark a feature complete merely because an endpoint exists.
