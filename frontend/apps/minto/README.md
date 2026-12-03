# Minto web

React/Vite application for customer shopping and picker, rider, and admin operations.

## Source layout

```text
src/
├── app/                 Application composition and role switching
├── features/
│   ├── customer/        Customer order history, addresses, and service screens
│   └── staff/           Picker and rider workspaces
├── shared/
│   ├── api/             Shared API client and session helpers
│   └── data/            Seed/demo catalogue and role data
├── styles/              Global and feature stylesheets
└── main.tsx             Browser entry point
```

The customer storefront and role dashboards are currently composed in `src/app/MintoApp.tsx`; feature-specific components and shared resources live in their own folders. This keeps the current single-app deployment intact while making further feature extraction straightforward.

## Role-based application

- `customer@minto.local`: storefront, JSON catalogue, search, cart, checkout, and order history.
- `picker@minto.local`: picking queue and order state transitions.
- `rider@minto.local`: delivery queue, pickup handoff, and delivery transitions.
- `admin@minto.local`: operational metrics plus access to picker and rider consoles.

All development accounts use password `Minto@123`. Customer commerce and the admin dashboard load authenticated API records. API failures must not create local orders or report successful mutations. Checkout currently offers COD; online payments require a provider integration. Some secondary picker/rider screens still contain sample state; see `../../../docs/requirements-status.md` from the workspace documentation map for the audited limitations.

```powershell
npm install
npm run dev
npm run build
```
