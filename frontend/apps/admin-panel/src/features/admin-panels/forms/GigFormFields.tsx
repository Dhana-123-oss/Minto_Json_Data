import { FormField } from './FormField';

export function GigFormFields() {
  return (
    <>
      <FormField name="title" label="Gig title" required />
      <FormField name="area" label="Area" required />
      <div className="form-row">
        <FormField name="startsAt" label="Starts at" type="datetime-local" required />
        <FormField name="endsAt" label="Ends at" type="datetime-local" required />
      </div>
      <div className="form-row">
        <FormField name="minimumHourlyPay" label="Minimum hourly pay (₹)" type="number" min="0" required />
        <FormField name="maximumHourlyPay" label="Maximum hourly pay (₹)" type="number" min="0" required />
      </div>
      <div className="form-row">
        <FormField name="incentive" label="Incentive (₹)" type="number" min="0" defaultValue="0" />
        <FormField name="extraCharge" label="Extra charge (₹)" type="number" min="0" defaultValue="0" />
      </div>
      <FormField name="note" label="Note (optional)" />
    </>
  );
}
