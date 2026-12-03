# MINTO Delivery Partner

Mobile-first rider application for phone registration, identity/onboarding submission and application status. Approved partners can continue to the operational workspace. Vite runs on port 5174.

Run `pnpm install` from the frontend root, copy `.env.example` to `.env`, then run `pnpm --filter @minto/delivery-partner-app dev`.

New partners register with their legal name and mobile OTP, then provide personal details, vehicle information, verification references, a selfie and bank details. The backend encrypts bank account numbers and selfie data at rest. Review submissions are recorded as pending until an administrator reviews them through the existing rider KYC review endpoint.

Before production use, configure a real OTP delivery service, Aadhaar/PAN/licence/vehicle verification providers, a persistent ASP.NET data-protection key ring (`DataProtection__KeysDirectory`), and `VITE_RIDER_APP_DOWNLOAD_URL` with the approved MINTO Rider app listing. The current development OTP endpoint is development-only; the verification references are queued for manual review and do not represent live government/provider verification. Play Store packaging and publication are not part of this Vite app.
