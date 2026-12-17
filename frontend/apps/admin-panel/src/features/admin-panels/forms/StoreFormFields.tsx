import { useState } from 'react';
import { FormField } from './FormField';

export function StoreFormFields() {
  const [allDay, setAllDay] = useState(false);
  const [locating, setLocating] = useState(false);
  const [locationMessage, setLocationMessage] = useState('');

  async function findCoordinates() {
    const address = (document.querySelector<HTMLInputElement>('[name="address"]')?.value || '').trim();
    if (!address) {
      setLocationMessage('Enter the store address first.');
      return;
    }
    setLocating(true);
    setLocationMessage('');
    try {
      const normalizedAddress = address.replace(/\s+/g, ' ').replace(/,+/g, ',').trim().replace(/,$/, '');
      const queries = [
        normalizedAddress,
        `${normalizedAddress}, Salem, Tamil Nadu, India`,
      ];
      let match: { lat: string; lon: string; display_name: string } | undefined;
      for (const place of [...new Set(queries)]) {
        const query = new URLSearchParams({ q: place, format: 'jsonv2', limit: '1', countrycodes: 'in' });
        const response = await fetch(`https://nominatim.openstreetmap.org/search?${query}`, {
          headers: { 'Accept-Language': 'en' },
        });
        if (!response.ok) throw new Error('Location search is unavailable. Enter coordinates manually.');
        const results = await response.json() as Array<{ lat: string; lon: string; display_name: string }>;
        if (results.length) {
          match = results[0];
          break;
        }
      }
      if (!match) throw new Error('Could not match that address. Add a nearby landmark or enter the coordinates manually.');
      const latitude = document.querySelector<HTMLInputElement>('[name="latitude"]');
      const longitude = document.querySelector<HTMLInputElement>('[name="longitude"]');
      if (latitude) latitude.value = Number(match.lat).toFixed(6);
      if (longitude) longitude.value = Number(match.lon).toFixed(6);
      setLocationMessage(`Coordinates found for ${match.display_name}. Check the pin location before creating the store.`);
    } catch (error) {
      setLocationMessage(error instanceof Error ? error.message : 'Could not find this address.');
    } finally {
      setLocating(false);
    }
  }

  return (
    <>
      <FormField name="name" label="Store name" required />
      <FormField name="address" label="Address" required />
      <div className="store-location-actions">
        <button type="button" className="secondary-button" disabled={locating} onClick={() => void findCoordinates()}>
          {locating ? 'Finding coordinates…' : 'Find coordinates from address'}
        </button>
        {locationMessage && <small role="status">{locationMessage}</small>}
      </div>
      <div className="form-row">
        <FormField name="latitude" label="Latitude" type="number" required />
        <FormField name="longitude" label="Longitude" type="number" required />
      </div>
      <label className="store-all-day">
        <input type="checkbox" checked={allDay} onChange={event => setAllDay(event.target.checked)} />
        <span><b>Open 24 hours</b><small>Set hours to 00:00–23:59</small></span>
      </label>
      {allDay && <>
        <input type="hidden" name="opensAt" value="00:00" />
        <input type="hidden" name="closesAt" value="23:59" />
      </>}
      {!allDay && <div className="form-row">
        <FormField name="opensAt" label="Opens at" type="time" defaultValue="08:00" required />
        <FormField name="closesAt" label="Closes at" type="time" defaultValue="22:00" required />
      </div>}
      <FormField name="deliveryRadiusKm" label="Delivery radius (km)" type="number" defaultValue="5" />
    </>
  );
}
