# Minto documentation map

This is the entry point for the Minto grocery ordering and delivery application. Read the guides in order when setting up the project or changing a workflow.

The JewelERP-style [MVP specification pack](../documents/docs/source/minto/start-here.md) links requirements, screen controls, API contracts and acceptance evidence. Start with [MVP 1](../documents/docs/source/minto/mvp1.md) and [coverage](../documents/docs/source/minto/coverage.md). The current release status is [requirements-status.md](requirements-status.md).

| Minto capability | What it covers | Guide |
|---|---|---|
| Product overview | Users, roles, business flow, current scope | [Product overview](../documents/docs/source/minto/product-overview.md) |
| Run locally | API, web app, development data, infrastructure | [Backend run locally](../backend/docs/guides/00-run-locally.md), [Frontend run locally](../frontend/docs/guides/00-run-locally.md) |
| Architecture | Modular monolith, context/container diagrams, SignalR topology, current-vs-target gaps | [Architecture](../documents/docs/source/minto/architecture.md) |
| Modules and apps | Backend ownership and five-role app boundaries | [Modules and apps](../documents/docs/source/minto/modules-and-apps.md) |
| Customer ordering | Catalogue, cart, checkout, inventory reservation | [Customer workflow](../documents/docs/source/minto/customer-workflow.md) |
| Picker and rider operations | Queues, transitions, pickup verification, delivery | [Operations workflow](../documents/docs/source/minto/operations.md) |
| API | Implemented routes, examples, auth, errors, versioning | [API contract](../documents/docs/source/minto/api-contract.md) |
| Dispatch | Proposed store and nearest-partner allocation algorithm | [Dispatch](../documents/docs/source/minto/dispatch.md) |
| End-to-end flows | Order, cancellation, refund, real-time tracking sequences | [Flows](../documents/docs/source/minto/flows.md) |
| Database | Entities, relationships, indexes, initial schema | [Data model](../documents/docs/source/minto/data-model.md), [SQL schema](../documents/docs/source/minto-initial-schema.sql) |
| Add backend behavior | Feature slices, endpoints, tests | [Add a backend feature](../backend/docs/guides/01-add-a-backend-feature.md) |
| Add frontend behavior | Screens, API calls, role-aware UI, testing | [Add a frontend feature](../frontend/docs/guides/01-add-a-frontend-feature.md) |
| Production readiness | Environment matrix, integrations, CI/CD, cloud and monitoring | [Deployment and operations](../documents/docs/source/minto/deployment-and-operations.md) |
| Security and quality | Security checklist and multi-layer testing strategy | [Security](../documents/docs/source/minto/security.md), [Testing](../documents/docs/source/minto/testing.md) |
| MVP roadmap | Phase 1–3 scope and acceptance gates | [Roadmap](../documents/docs/source/minto/mvp-roadmap.md) |
| Contribution reference | Change process, terms, documentation history | [Contributing](../documents/docs/source/minto/contributing.md), [Glossary](../documents/docs/source/minto/glossary.md), [Changelog](../documents/docs/source/minto/changelog.md) |

## Repository layout

```text
D:\Minto/
├── backend/          ASP.NET Core API, domain workflow, persistence, tests
├── frontend/         React/Vite customer and operations application
├── documents/        Product, architecture, API, operations, and schema docs
├── docs/             Workspace documentation map
└── Reference_images/ Customer and rider UI reference images
```

The source of truth for an implemented behavior is the code under `backend/src`, `backend/tests`, and `frontend/apps/minto`. If a guide and the code disagree, update the guide in the same change. The requested locked target is .NET 8 and five React/Vite apps; the inspected checkout currently targets .NET 10 and has one frontend app. The architecture pages distinguish that target from current implementation.
