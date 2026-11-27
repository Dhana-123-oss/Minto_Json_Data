# Minto web

React/Vite application for customer shopping and picker, rider, and admin operations.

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
