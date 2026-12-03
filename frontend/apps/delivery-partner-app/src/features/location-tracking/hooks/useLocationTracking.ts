import { useState } from 'react';
import { api } from '../../../services/api';
import { currentLocation } from '../services/location.service';
export function useLocationTracking() { const [sharing, setSharing] = useState(false); const [error, setError] = useState(''); async function share(orderId: string) { setSharing(true); setError(''); try { await api(`/features/orders/${orderId}/location`, await currentLocation()); } catch (cause) { setError(cause instanceof Error ? cause.message : 'Location could not be shared.'); } finally { setSharing(false); } } return { share, sharing, error }; }
