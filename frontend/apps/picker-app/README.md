# Minto Picker

Mobile first picker workspace for store shifts, order queues, item barcode and quantity verification, packing quality checks, and rider handover. Vite runs on port 5175.

Run `pnpm install` from the frontend root, copy `.env.example` to `.env`, then run `pnpm --filter @minto/picker-app dev`.

Picker sign-in uses the shared Minto identity API. Demo password access is available with the API's picker account. The camera scanner uses ZXing for browser-based barcode detection; open the app on `localhost` or HTTPS and allow camera access. During local Development, enter or scan `123` to verify an item. Outside Development, verification currently expects the item's product ID code; mapping retail UPCs into catalog data remains future work.
