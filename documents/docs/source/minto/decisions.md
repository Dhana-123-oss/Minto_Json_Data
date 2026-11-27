# Product and implementation decisions

## 27 November 2026 — connected pilot before provider rollout

- Retain React/Vite and the ASP.NET Core modular monolith in the existing local workspace. No hosted front-end-only copy is published against a localhost backend.
- Preserve working commerce and management paths. Replace exposed picker/rider sample workflows with connected staff workspaces; keep legacy code isolated for later cleanup.
- Use one green visual system across customer, fulfilment and operations. Retain Minto branding instead of unrelated delivery-app identities.
- COD is the working checkout option. Online payment, wallet, routing, native scanning and production identity remain explicit integration gates.
- Recurring essentials records store-planning preferences; automatic ordering is out of this implementation's verified scope.
- Follow JewelERP's requirements-to-screen-to-API-to-test structure, using Minto-specific requirement IDs and acceptance scripts. Backup reference files remain unchanged.
- Read-only and mutation checks are reported separately from browser verification. No “perfect” or “fully production-ready” assertion is made without evidence.
