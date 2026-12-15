import { useEffect, useState } from 'react';
import { api } from '../../../services/api';
import { currentLocation } from '../services/location.service';
export function useLocationTracking(activeOrderId?: string) {
  const [sharing, setSharing] = useState(false); const [error, setError] = useState('');
  useEffect(() => {
    if (!activeOrderId || !navigator.geolocation) { setSharing(false); return; }
    let lastSent = 0; let active = true; setError(''); setSharing(true);
    const watch = navigator.geolocation.watchPosition(({ coords }) => {
      if (!active || Date.now() - lastSent < 10000) return;
      lastSent = Date.now();
      void api(`/features/orders/${activeOrderId}/location`, { latitude: coords.latitude, longitude: coords.longitude }).catch(cause => {
        if (active) setError(cause instanceof Error ? cause.message : 'Live location could not be shared.');
      });
    }, () => { if (active) setError('Allow location access to share live delivery tracking.'); }, { enableHighAccuracy: true, maximumAge: 3000, timeout: 15000 });
    return () => { active = false; navigator.geolocation.clearWatch(watch); setSharing(false); };
  }, [activeOrderId]);
  async function share(orderId: string) { setError(''); try { await api(`/features/orders/${orderId}/location`, await currentLocation()); } catch (cause) { setError(cause instanceof Error ? cause.message : 'Location could not be shared.'); } }
  return { share, sharing, error };
}
