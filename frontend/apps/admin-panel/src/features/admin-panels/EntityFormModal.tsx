import { useState } from 'react';
import type { FormEvent } from 'react';
import { ArrowUpRight, X } from 'lucide-react';
import type { Category } from '../../types/admin';
import { CategoryFormFields } from './forms/CategoryFormFields';
import { CouponFormFields } from './forms/CouponFormFields';
import { GigFormFields } from './forms/GigFormFields';
import { ProductFormFields } from './forms/ProductFormFields';
import { RefundFormFields } from './forms/RefundFormFields';
import { StoreFormFields } from './forms/StoreFormFields';

type EntityFormModalProps = {
  type: string;
  categories: Category[];
  onClose: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
};

const formTitles: Record<string, string> = {
  store: 'Create a store',
  coupon: 'Create a coupon',
  product: 'Create a product',
  category: 'Create a category',
  gig: 'Create a delivery gig',
  refund: 'Create & approve refund',
};

export function EntityFormModal({ type, categories, onClose, onSubmit }: EntityFormModalProps) {
  const [calculatedPrice, setCalculatedPrice] = useState<number | null>(null);

  function updateCalculatedPrice(event: FormEvent<HTMLFormElement>) {
    if (type !== 'product') return;

    const formData = new FormData(event.currentTarget);
    const unitFactors: Record<string, number> = { g: 1, kg: 1000, ml: 1, l: 1000, each: 1 };
    const price = Number(formData.get('price'));
    const priceQuantity = Number(formData.get('priceQuantity'));
    const sellingQuantity = Number(formData.get('sellingQuantity'));
    const priceFactor = unitFactors[String(formData.get('priceUnit'))];
    const sellingFactor = unitFactors[String(formData.get('sellingUnit'))];

    const result = price > 0 && priceQuantity > 0 && sellingQuantity > 0 && priceFactor && sellingFactor
      ? Math.round((price * sellingQuantity * sellingFactor / (priceQuantity * priceFactor) + Number.EPSILON) * 100) / 100
      : null;
    setCalculatedPrice(result);
  }

  function renderFields() {
    switch (type) {
      case 'store': return <StoreFormFields />;
      case 'coupon': return <CouponFormFields />;
      case 'product': return <ProductFormFields categories={categories} calculatedPrice={calculatedPrice} />;
      case 'category': return <CategoryFormFields categories={categories} />;
      case 'gig': return <GigFormFields />;
      default: return <RefundFormFields />;
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={event => {
      if (event.target === event.currentTarget) onClose();
    }}>
      <form className="modal" onInput={updateCalculatedPrice} onSubmit={onSubmit}>
        <div className="modal-head">
          <div>
            <span className="eyebrow">CENTRAL ADMIN</span>
            <h2>{formTitles[type] ?? formTitles.refund}</h2>
          </div>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Close">
            <X size={18} />
          </button>
        </div>

        {renderFields()}

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onClose}>Cancel</button>
          <button className="primary-button compact">
            {type === 'refund' ? 'Create & approve' : type === 'store' ? 'Create Store' : 'Submit to API'}
            <ArrowUpRight size={15} />
          </button>
        </div>
      </form>
    </div>
  );
}
