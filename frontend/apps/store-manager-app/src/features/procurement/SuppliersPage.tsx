import { useState, type FormEvent } from 'react';
import type { Product, PurchaseOrder, Store, Supplier } from '../../types';

type SuppliersPageProps = {
  suppliers: Supplier[];
  purchaseOrders: PurchaseOrder[];
  stores: Store[];
  products: Product[];
  busy: boolean;
  storeId: string;
  onAddSupplier: (name: string, contact: string) => Promise<void>;
  onCreatePurchaseOrder: (supplierId: string, productId: string, quantity: number) => Promise<void>;
};

export function SuppliersPage({
  suppliers,
  purchaseOrders,
  stores,
  products,
  busy,
  storeId,
  onAddSupplier,
  onCreatePurchaseOrder,
}: SuppliersPageProps) {
  const [supplierName, setSupplierName] = useState('');
  const [supplierContact, setSupplierContact] = useState('');
  const [supplierId, setSupplierId] = useState('');
  const [productId, setProductId] = useState('');
  const [quantity, setQuantity] = useState(10);

  async function addSupplier(event: FormEvent) {
    event.preventDefault();
    if (!supplierName.trim()) return;
    await onAddSupplier(supplierName.trim(), supplierContact.trim());
    setSupplierName('');
    setSupplierContact('');
  }

  async function createPurchaseOrder(event: FormEvent) {
    event.preventDefault();
    if (!supplierId || !productId || quantity < 1) return;
    await onCreatePurchaseOrder(supplierId, productId, quantity);
  }

  return (
    <section className="content-panel">
      <div className="section-heading">
        <div><small>PROCUREMENT</small><h2>Suppliers &amp; purchase orders</h2></div>
      </div>
      <form className="form-row" onSubmit={addSupplier}>
        <input required placeholder="Supplier name" value={supplierName} onChange={event => setSupplierName(event.target.value)} />
        <input placeholder="Contact details" value={supplierContact} onChange={event => setSupplierContact(event.target.value)} />
        <button className="primary-button" disabled={busy}>Add supplier</button>
      </form>
      <div className="data-table">
        <div className="data-header"><span>SUPPLIER</span><span>CONTACT</span><span>STATUS</span></div>
        {suppliers.map(supplier => (
          <div className="data-row" key={supplier.id}>
            <b>{supplier.name}</b><span>{supplier.contact || '—'}</span><span>{supplier.active ? 'Active' : 'Inactive'}</span>
          </div>
        ))}
      </div>

      <h3 className="subsection-title">Create a purchase order</h3>
      <form className="form-row" onSubmit={createPurchaseOrder}>
        <select required value={supplierId} onChange={event => setSupplierId(event.target.value)}>
          <option value="">Choose supplier</option>
          {suppliers.map(supplier => <option key={supplier.id} value={supplier.id}>{supplier.name}</option>)}
        </select>
        <select required value={productId} onChange={event => setProductId(event.target.value)}>
          <option value="">Choose product</option>
          {products.map(product => <option key={product.id} value={product.id}>{product.name}</option>)}
        </select>
        <input type="number" min="1" value={quantity} onChange={event => setQuantity(Number(event.target.value))} />
        <button className="primary-button" disabled={busy || !storeId}>Create PO</button>
      </form>
      <div className="data-table">
        <div className="data-header"><span>ORDER</span><span>SUPPLIER / BRANCH</span><span>STATUS</span></div>
        {purchaseOrders.map(order => (
          <div className="data-row" key={order.id}>
            <b>PO #{order.id.slice(-8).toUpperCase()}</b>
            <span>{suppliers.find(item => item.id === order.supplierId)?.name || order.supplierId} · {stores.find(item => item.id === order.storeId)?.name || order.storeId}</span>
            <span>{order.status}</span>
          </div>
        ))}
      </div>
    </section>
  );
}
