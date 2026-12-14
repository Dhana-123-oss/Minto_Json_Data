import type { Category } from '../../../types/admin';
import { FormField } from './FormField';

type CategoryFormFieldsProps = {
  categories: Category[];
};

export function CategoryFormFields({ categories }: CategoryFormFieldsProps) {
  const categoryOptions = (parentId: string | null, depth = 0): { category: Category; label: string }[] =>
    categories
      .filter(category => category.parentCategoryId === parentId)
      .flatMap(category => [
        { category, label: `${'— '.repeat(depth)}${category.name}` },
        ...categoryOptions(category.id, depth + 1),
      ]);

  return (
    <>
      <FormField name="name" label="Category name" required />
      <label className="field">
        Parent category
        <select name="parentCategoryId" defaultValue="">
          <option value="">None (top-level category)</option>
          {categoryOptions(null).map(({ category, label }) => (
            <option key={category.id} value={category.id}>{label}</option>
          ))}
        </select>
      </label>
      <FormField name="sortOrder" label="Display order" type="number" min="0" defaultValue="0" />
    </>
  );
}
