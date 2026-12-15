import React from 'react';
import { createRoot } from 'react-dom/client';
import { RouterProvider } from 'react-router-dom';
import { router } from './app/router';
import { Providers } from './app/providers';
import { ErrorBoundary } from './app/ErrorBoundary';
import { registerServiceWorker } from './pwa/register-service-worker';
import './styles/globals.css';
import './styles/open-box-delivery.css';
import './styles/checkout-location.css';
import './styles/address-picker.css';
import './styles/address-picker-overrides.css';
import './styles/customer-workspace.css';

createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <ErrorBoundary><Providers><RouterProvider router={router} /></Providers></ErrorBoundary>
  </React.StrictMode>,
);

if (import.meta.env.PROD) registerServiceWorker();
