import { FormField } from './FormField';

export function RefundFormFields() {
  return (
    <>
      <FormField name="orderId" label="Order ID" placeholder="Persisted order UUID" required />
      <FormField name="complaintId" label="Complaint ID (optional)" />
      <FormField name="amount" label="Refund amount (₹)" type="number" min="0.01" step="0.01" required />
    </>
  );
}
