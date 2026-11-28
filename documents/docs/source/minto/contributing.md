# Contributing to Minto

**Purpose:** keep implementation, product requirements, and generated documentation aligned.
**Audience:** developers, QA, product contributors.
**Prerequisites:** [Start here](start-here.md), [Run locally](run-locally.md).

## Change process

1. Identify the source of truth: product behavior in `documents/docs/source/minto/`, API behavior in `backend/src/`, tests in `backend/tests/`, and UI behavior in `frontend/apps/minto/`.
2. Keep changes within the existing modular monolith and React/Vite application structure unless an accepted decision changes it.
3. Update docs and acceptance evidence with behavior changes. Label roadmap proposals; do not silently document planned integrations as live.
4. Add unit and integration tests for business invariants; add PostgreSQL tests for relational behavior.
5. Run backend build/tests and frontend build before submitting.
6. Regenerate the handbook with `node documents/docs/tools/build-minto-docs.mjs` when source pages change.
7. Review generated output and links; commit source and generated site together if the generated handbook is tracked.

## Conventions

- Use typed request/response contracts and server-side authorization.
- Monetary values need explicit currency and precision; never trust client-calculated totals.
- State transitions must be guarded, idempotent where retried, and auditable.
- Avoid secrets and real personal data in examples, tests, logs, and screenshots.
- Use Mermaid fenced blocks for system/flow diagrams. Keep diagrams consistent with code and mark target-state flows.

## Next steps

- [Testing](testing.md) · [API contract](api-contract.md) · [Changelog](changelog.md)
