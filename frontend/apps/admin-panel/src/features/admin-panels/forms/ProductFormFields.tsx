import type { Category } from '../../../types/admin';
import { money } from '../../../app/adminConfig';
import { FormField } from './FormField';

type ProductFormFieldsProps = {
  categories: Category[];
  calculatedPrice: number | null;
};

export function ProductFormFields({ categories, calculatedPrice }: ProductFormFieldsProps) {
  const categoryOptions = (parentId: string | null, depth = 0): { category: Category; label: string }[] =>
    categories
      .filter(category => category.parentCategoryId === parentId)
      .flatMap(category => [
        { category, label: `${'— '.repeat(depth)}${category.name}` },
        ...categoryOptions(category.id, depth + 1),
      ]);

  return (
    <>
      <FormField name="name" label="Product name" required />
      <label className="field">
        Category
        <select name="category" required defaultValue="">
          <option value="" disabled>Choose a category</option>
          {categoryOptions(null).map(({ category, label }) => (
            <option key={category.id} value={category.name}>{label}</option>
          ))}
        </select>
      </label>

      <div className="form-row">
        <FormField name="price" label="Price (₹)" type="number" min="0.01" step="0.01" required />
        <FormField name="priceQuantity" label="Price is for" type="number" min="0.001" step="0.001" defaultValue="1" required />
        <label className="field">
          Price unit
          <select name="priceUnit" defaultValue="kg">
            <option value="g">g</option><option value="kg">kg</option>
            <option value="ml">ml</option><option value="l">L</option><option value="each">each</option>
          </select>
        </label>
      </div>
      <p className="field-help">Enter the reference price, for example ₹50 for 1 kg.</p>

      <div className="form-row">
        <FormField name="sellingQuantity" label="Sell as" type="number" min="0.001" step="0.001" defaultValue="500" required />
        <label className="field">
          Selling unit
          <select name="sellingUnit" defaultValue="g">
            <option value="g">g</option><option value="kg">kg</option>
            <option value="ml">ml</option><option value="l">L</option><option value="each">each</option>
          </select>
        </label>
        <FormField name="stock" label="Opening stock (selling units)" type="number" min="0" defaultValue="0" required />
      </div>
      <p className="field-help">
        Calculated selling price: <b>{calculatedPrice === null ? '—' : money(calculatedPrice)}</b>.
        {' '}1 basket quantity means one selling unit.
      </p>
      <label className="field checkbox-field">
        <input name="isActive" type="checkbox" defaultChecked /> Active in catalogue
      </label>
    </>
  );
}
