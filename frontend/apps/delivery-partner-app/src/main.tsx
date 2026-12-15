import React from 'react';
import { createRoot } from 'react-dom/client';
import { RouterProvider } from 'react-router-dom';
import { router } from './app/router';
import { Providers } from './app/providers';
import { ErrorBoundary } from './app/ErrorBoundary';
import './styles/globals.css';
import './styles/onboarding.css';
import './styles/auth-and-workflow.css';
import './styles/rider-workspace.css';

createRoot(document.getElementById('root')!).render(<React.StrictMode><ErrorBoundary><Providers><RouterProvider router={router}/></Providers></ErrorBoundary></React.StrictMode>);
if (import.meta.env.PROD) void import('./pwa/register-service-worker').then(({ registerServiceWorker }) => registerServiceWorker());
