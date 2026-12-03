import type { PickerItem } from '../../../types';
export function ProductChecklist({ items }: { items: PickerItem[] }) { return <ul className="checklist">{items.map(item=><li key={item.id}>{item.picked>=item.quantity?'✓':'○'} <span>{item.productName}</span><b>{item.picked}/{item.quantity}</b></li>)}</ul>; }
