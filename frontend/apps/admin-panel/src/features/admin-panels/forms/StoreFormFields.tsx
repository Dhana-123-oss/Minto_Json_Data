import { FormField } from './FormField';

export function StoreFormFields() {
  return (
    <>
      <FormField name="name" label="Store name" required />
      <FormField name="address" label="Address" required />
      <div className="form-row">
        <FormField name="latitude" label="Latitude" type="number" required />
        <FormField name="longitude" label="Longitude" type="number" required />
      </div>
      <div className="form-row">
        <FormField name="opensAt" label="Opens at" defaultValue="08:00" />
        <FormField name="closesAt" label="Closes at" defaultValue="22:00" />
      </div>
      <FormField name="deliveryRadiusKm" label="Delivery radius (km)" type="number" defaultValue="5" />
    </>
  );
}
