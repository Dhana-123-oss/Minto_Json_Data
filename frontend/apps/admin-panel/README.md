# Minto Central Admin

Enterprise operations dashboard for Minto, served on port 5177. Start it from the frontend workspace with `pnpm --filter @minto/admin-panel dev` after the API is running.

The panel uses the Admin role and the existing `/api/v1` identity, operations, and features endpoints. Configure `VITE_API_URL` in `.env.local` when the API is hosted elsewhere. The demo account is `admin@minto.local` / `Minto@123`.

MFA and several broad enterprise areas in the folder map (for example geography and tax reports) do not have backing endpoints in this API yet. The UI identifies these as unavailable rather than showing sample records. MFA is explicitly marked as needing an identity-provider integration.
