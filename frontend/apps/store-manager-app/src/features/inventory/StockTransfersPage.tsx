import { useState, type FormEvent } from 'react';
import type { Product, Store, Transfer } from '../../types';

type StockTransfersPageProps = {
  transfers: Transfer[];
  stores: Store[];
  products: Product[];
  busy: boolean;
  onCreate: (fromStoreId: string, toStoreId: string, productId: string, quantity: number) => Promise<void>;
  onAction: (id: string, action: 'dispatch' | 'receive' | 'reject') => Promise<void>;
};

export function StockTransfersPage({ transfers, stores, products, busy, onCreate, onAction }: StockTransfersPageProps) {
  const [fromStoreId, setFromStoreId] = useState('');
  const [toStoreId, setToStoreId] = useState('');
  const [productId, setProductId] = useState('');
  const [quantity, setQuantity] = useState(1);

  async function requestTransfer(event: FormEvent) {
    event.preventDefault();
    if (!fromStoreId || !toStoreId || fromStoreId === toStoreId || !productId || quantity < 1) return;
    await onCreate(fromStoreId, toStoreId, productId, quantity);
  }

  return (
    <>
      <section className="content-panel">
        <div className="section-heading">
          <div><small>BRANCH REPLENISHMENT</small><h2>Stock transfers</h2><p>Request movement of a product between branches.</p></div>
        </div>
        <form className="form-row" onSubmit={requestTransfer}>
          <select required value={fromStoreId} onChange={event => setFromStoreId(event.target.value)}>
            <option value="">From branch</option>
            {stores.map(store => <option key={store.id} value={store.id}>{store.name}</option>)}
          </select>
          <select required value={toStoreId} onChange={event => setToStoreId(event.target.value)}>
            <option value="">To branch</option>
            {stores.map(store => <option key={store.id} value={store.id}>{store.name}</option>)}
          </select>
          <select required value={productId} onChange={event => setProductId(event.target.value)}>
            <option value="">Product</option>
            {products.map(product => <option key={product.id} value={product.id}>{product.name}</option>)}
          </select>
          <input type="number" min="1" value={quantity} onChange={event => setQuantity(Number(event.target.value))} />
          <button className="primary-button" disabled={busy || fromStoreId === toStoreId}>Request transfer</button>
        </form>
        <div className="data-table">
          <div className="data-header"><span>PRODUCT</span><span>ROUTE</span><span>QUANTITY / STATUS</span></div>
          {transfers.map(transfer => (
            <div className="data-row" key={transfer.id}>
              <b>{products.find(product => product.id === transfer.productId)?.name || transfer.productId}</b>
              <span>{stores.find(store => store.id === transfer.fromStoreId)?.name || transfer.fromStoreId} → {stores.find(store => store.id === transfer.toStoreId)?.name || transfer.toStoreId}</span>
              <span>{transfer.quantity} · {transfer.status}</span>
            </div>
          ))}
        </div>
      </section>

      <section className="content-panel">
        <h3 className="subsection-title">Dispatch and receipt workflow</h3>
        {transfers.map(transfer => (
          <div className="simple-row" key={`flow-${transfer.id}`}>
            <b>{products.find(product => product.id === transfer.productId)?.name || transfer.productId} · {transfer.quantity} · {transfer.status}</b>
            <span>
              {transfer.status === 'Requested' && <>
                <button className="small-action" disabled={busy} onClick={() => void onAction(transfer.id, 'dispatch')}>Dispatch from source</button>
                <button className="small-action danger-action" disabled={busy} onClick={() => void onAction(transfer.id, 'reject')}>Reject</button>
              </>}
              {transfer.status === 'Dispatched' && (
                <button className="small-action" disabled={busy} onClick={() => void onAction(transfer.id, 'receive')}>Confirm destination receipt</button>
              )}
            </span>
          </div>
        ))}
      </section>
    </>
  );
}
