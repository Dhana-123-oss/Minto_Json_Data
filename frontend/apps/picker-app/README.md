# Minto Picker

Mobile first picker workspace for store shifts, order queues, item barcode and quantity verification, packing quality checks, and rider handover. Vite runs on port 5175.

Run `pnpm install` from the frontend root, copy `.env.example` to `.env`, then run `pnpm --filter @minto/picker-app dev`.

Picker sign-in uses mobile OTP through the shared Minto identity API. In development, use the picker demo phone `9876543211` and OTP `123456`; managed picker accounts need a unique mobile number on their staff record. The API must be configured with an SMS OTP provider before enabling OTP outside development. The camera scanner uses ZXing for browser-based barcode detection; open the app on `localhost` or HTTPS and allow camera access. Product verification matches the assigned product's catalog SKU (set by an administrator) or product ID; `123` remains a development-only test code.

Pickers can claim or decline an available order. Declined orders remain available to other pickers at that store, and the decline reason is written to the operations audit log.
