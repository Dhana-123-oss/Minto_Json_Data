# Minto Frontend

Monorepo for Minto customer, delivery partner, picker, store manager, and Central Admin applications.

## Customer app

Run ""pnpm install"" then ""pnpm dev:customer"". The customer app serves on port 5173. See ""docs/"" for setup and architecture.

## Admin panel

Run `npm install` once, then `npm run dev` from the workspace root to start Minto Central Admin on port 5177. The root npm workspace currently includes the admin panel. Use `pnpm dev:customer` to start the customer app on port 5173. Set `VITE_API_URL` in `apps/admin-panel/.env.local` to the API root; it defaults to `http://localhost:5080/api/v1`. See [the admin panel README](apps/admin-panel/README.md) for role access and current API coverage.
