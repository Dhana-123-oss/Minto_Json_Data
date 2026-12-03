# Minto Customer

Mobile first React storefront and progressive web app for grocery customers. It includes a product catalog, category and text filtering, persistent basket, customer checkout, and order confirmation view.

## Run locally

From `frontend/`, run `pnpm install` and then `pnpm dev:customer`. Vite serves the app on port 5173.

## Customer API

Set `VITE_API_URL` to the backend API root. The customer app loads its catalog from `/commerce/products`, supports development OTP sign-in and customer registration, and submits COD orders to `/commerce/orders`. Development OTP is returned by the API for local use; production OTP still requires an identity provider.

For local development, start the API on `http://localhost:5080` and the customer app on port `5173`. The seeded customer can sign in with `9876543212`; use the development code returned by the API (currently `123456`). New customers can use **Create account** and verify a development code before shopping.
