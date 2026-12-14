import type { PickerHistoryResponse, PickerStore } from '../../../types';

type HistoryPageProps = {
  history: PickerHistoryResponse | null;
  historySkip: number;
  stores: PickerStore[];
  loading: boolean;
  onPageChange: (skip: number) => void;
};

export function HistoryPage({ history, historySkip, stores, loading, onPageChange }: HistoryPageProps) {
  const total = history?.total ?? 0;
  const items = history?.items ?? [];

  return (
    <section className="panel picker-history-panel">
      <small className="eyebrow">PICKING HISTORY · {total} ORDERS</small>
      <h2>Orders you have worked on</h2>
      {items.length ? items.map(order => (
        <article className="history-order" key={order.id}>
          <header>
            <div>
              <b>Order #{order.id.slice(-8).toUpperCase()}</b>
              <small>{new Date(order.completedAt).toLocaleString()} · {stores.find(store => store.id === order.storeId)?.name || order.storeId || 'Store'}</small>
            </div>
            <span className="pill">{order.status.replace(/([a-z])([A-Z])/g, '$1 $2')}</span>
          </header>
          <div className="history-products">
            {order.products.map((product, index) => (
              <span key={`${order.id}-${index}`}>
                {product.productName} · {product.pickedQuantity}/{product.quantity}
                {product.missingQuantity ? ` · ${product.missingQuantity} unavailable` : ''}
              </span>
            ))}
          </div>
        </article>
      )) : <p className="muted">Orders you pick will appear here.</p>}

      <div className="history-pagination">
        <button className="button-secondary" disabled={historySkip === 0 || loading} onClick={() => onPageChange(Math.max(0, historySkip - 25))}>Previous</button>
        <span>{total ? historySkip + 1 : 0}–{Math.min(historySkip + items.length, total)} of {total}</span>
        <button className="button-secondary" disabled={!history || historySkip + 25 >= history.total || loading} onClick={() => onPageChange(historySkip + 25)}>Next</button>
      </div>
    </section>
  );
}
