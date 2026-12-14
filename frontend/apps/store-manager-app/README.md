# Minto Store Manager

Responsive web dashboard for branch status, stock and product management, suppliers, purchase orders, transfers, team shifts, and reports. The Vite development server runs on port 5176.

Run `pnpm install` from the frontend root, copy `.env.example` to `.env`, then run `pnpm --filter @minto/store-manager-app dev`.

Sign in with a Manager account through the Minto identity API. The manager workspace includes a live order board with picker assignment, package and quality supervision, store scoped price overrides, batches and expiry dates, store capacity controls, and audit history. Store reports and operational records are loaded through manager-scoped API routes. The live order board refreshes every 10 seconds.

Managers can create employee logins for the selected branch, edit employee details, reset passwords, and deactivate or reactivate access. New employee passwords must be at least 12 characters. Employee roles are Picker, Store Staff, and Supervisor.
