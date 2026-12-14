import { FormField } from './FormField';

export function CouponFormFields() {
  return (
    <>
      <FormField name="code" label="Coupon code" required />
      <div className="form-row">
        <FormField name="amount" label="Discount amount (₹)" type="number" required />
        <FormField name="minimumOrderValue" label="Minimum order (₹)" type="number" required />
      </div>
      <FormField name="expiresAt" label="Expiry date" type="date" required />
    </>
  );
}
