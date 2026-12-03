# Minto Store Manager

Responsive web dashboard for branch status, stock and product management, suppliers, purchase orders, transfers, team shifts, and reports. The Vite development server runs on port 5176.

Run `pnpm install` from the frontend root, copy `.env.example` to `.env`, then run `pnpm --filter @minto/store-manager-app dev`.

Sign in with a Manager account through the Minto identity API. Inventory and branch mutations are persisted through the existing API. The current API does not expose a manager-scoped live order list or store-specific sales series, so those views are marked as unavailable instead of using sample data.
