import { AssignedOrderCard } from '../../order-queue/components/AssignedOrderCard';
import { PickingTimer } from '../../order-queue/components/PickingTimer';
import { OrderQueuePage } from '../../order-queue/pages/OrderQueuePage';
import { PickingListPage } from '../../picking-list/pages/PickingListPage';
import { PackingPage } from '../../packing/pages/PackingPage';
import type { PickerItem, PickerOrder, PickerOutOfStockReport, PickerPackage, PickerReplacement, PickerStore, PickerWorkspace } from '../../../types';
import type { QualityState } from '../../packing/components/PackingChecklist';
import type { OrderDetails, ReplacementProduct } from '../types';

type OrdersWorkspacePageProps = {
  orders: PickerOrder[];
  availableOrders: PickerOrder[];
  workspace: PickerWorkspace | null;
  stores: PickerStore[];
  activeShift: PickerWorkspace['shifts'][number] | undefined;
  online: boolean;
  selected: PickerOrder | undefined;
  selectedId: string;
  onSelectOrder: (id: string) => void;
  onClaimOrder: (id: string) => void;
  onRejectOrder: (id: string, reason: string) => void;
  loading: boolean;
  busy: boolean;
  items: PickerItem[];
  details: OrderDetails | null;
  codes: Record<string, string>;
  quantities: Record<string, string>;
  quality: QualityState;
  setQuality: (value: QualityState) => void;
  packages: PickerPackage[];
  setPackages: (value: PickerPackage[]) => void;
  products: ReplacementProduct[];
  reports: PickerOutOfStockReport[];
  onCodeChange: (id: string, value: string) => void;
  onQuantityChange: (id: string, value: string) => void;
  onVerifyItem: (item: PickerItem) => void;
  onCamera: (item: PickerItem) => void;
  onReportOutOfStock: (item: PickerItem, quantity: number, note: string) => void;
  onSuggestReplacement: (item: PickerItem, productId: string, reason: string) => void;
  onSaveQuality: () => void;
  onSavePackages: () => void;
  onHandover: (riderId: string, code: string) => void;
  onAdvance: () => void;
};

export function OrdersWorkspacePage(props: OrdersWorkspacePageProps) {
  const {
    orders, availableOrders, workspace, stores, activeShift, online, selected, selectedId,
    onSelectOrder, onClaimOrder, onRejectOrder, loading, busy, items, details, codes, quantities, quality,
    setQuality, packages, setPackages, products, reports, onCodeChange, onQuantityChange,
    onVerifyItem, onCamera, onReportOutOfStock, onSuggestReplacement, onSaveQuality,
    onSavePackages, onHandover, onAdvance,
  } = props;
  const pickedCount = items.reduce((total, item) => total + item.picked + item.missing, 0);
  const totalCount = items.reduce((total, item) => total + item.quantity, 0);
  const nextStatus = selected ? ({ Placed: 'Picking', Picking: 'Picked', Picked: 'Packed', Packed: 'ReadyForPickup' } as Record<string, string>)[selected.status] : undefined;
  const selectedIsUnclaimed = Boolean(selected && availableOrders.some(order => order.id === selected.id));

  return (
    <div className="work-columns">
      <section className="panel">
        <header className="panel-heading">
          <div><small className="eyebrow">FULFILLMENT QUEUE</small><h2>Assigned orders</h2></div>
          <span className="pill">{orders.length} orders</span>
        </header>
        {loading && !orders.length ? (
          <p className="muted">Loading queue…</p>
        ) : orders.length ? (
          <OrderQueuePage orders={orders} selectedId={selectedId} onSelect={onSelectOrder} />
        ) : (
          <div className="empty"><span>✓</span><h3>No assigned orders</h3><p>Claim an available order below or start your shift.</p></div>
        )}

        {online && <>
          <header className="panel-heading available-heading">
            <div><small className="eyebrow">{stores.find(store => store.id === activeShift?.storeId)?.name || 'YOUR STORE'}</small><h2>Available to claim</h2></div>
            <span className="pill">{availableOrders.length}</span>
          </header>
          {availableOrders.map(order => (
            <div className="available-order" key={order.id}>
              <AssignedOrderCard order={order} active={selectedId === order.id} onClick={() => onSelectOrder(order.id)} />
              <button className="button-secondary" disabled={busy} onClick={() => onClaimOrder(order.id)}>Claim order</button>
              <button className="button-secondary reject-order" disabled={busy} onClick={() => { const reason = window.prompt('Why are you declining this order?'); if (reason?.trim()) onRejectOrder(order.id, reason.trim()); }}>Decline</button>
            </div>
          ))}
        </>}
      </section>

      <section className="panel order-panel">
        {!selected ? (
          <div className="empty"><span>🧺</span><h3>Every order starts with a good pick.</h3><p>Select an order from your queue to see its items and next step.</p></div>
        ) : <>
          <header className="panel-heading">
            <div><small className="eyebrow">ORDER DETAILS</small><h2>#{selected.id.slice(-8).toUpperCase()}</h2></div>
            <span className="pill">{selected.status.replace(/([a-z])([A-Z])/g, '$1 $2')}</span>
          </header>
          <div className="order-facts">
            <span>⌖ {selected.address}</span>
            <span>{selected.paymentMethod} · ₹{selected.total.toFixed(0)}</span>
            <span>{selected.lines.length} distinct products</span>
          </div>

          {selected.status === 'Picking' ? (
            <>
              <PickingListPage
                order={selected}
                items={items}
                codes={codes}
                quantities={quantities}
                busy={busy}
                onCode={onCodeChange}
                onQuantity={onQuantityChange}
                onVerify={onVerifyItem}
                onCamera={onCamera}
                products={products}
                replacements={details?.replacements || []}
                reports={reports}
                onReport={onReportOutOfStock}
                onSubstitute={onSuggestReplacement}
              />
              {selected.createdAt && <PickingTimer startedAt={selected.createdAt} />}
            </>
          ) : (
            <ProductChecklistPanel items={items} />
          )}

          {['Picked', 'Packed', 'ReadyForPickup', 'Assigned', 'Accepted', 'ArrivedAtStore'].includes(selected.status) && (
            <PackingPage
              order={selected}
              items={items}
              quality={quality}
              setQuality={setQuality}
              packages={packages}
              setPackages={setPackages}
              details={details}
              onSaveQuality={onSaveQuality}
              onSavePackages={onSavePackages}
              onHandover={onHandover}
              busy={busy}
            />
          )}

          {nextStatus && !(selected.status === 'Placed' && selectedIsUnclaimed) && <button
            className="button-primary advance"
            disabled={busy || !online || (selected.status === 'Picking' && pickedCount < totalCount) || (selected.status === 'Packed' && !details?.quality?.packingComplete)}
            onClick={onAdvance}
          >
            {busy ? 'Saving…' : selected.status === 'Placed' ? 'Claim order & start picking' : selected.status === 'Picking' ? 'Finish picking →' : selected.status === 'Picked' ? 'Move to packing →' : 'Mark ready for pickup →'}
          </button>}
        </>}
      </section>
    </div>
  );
}

function ProductChecklistPanel({ items }: { items: PickerItem[] }) {
  return (
    <section className="contents-list">
      <b>ITEM CHECKLIST</b>
      {items.length ? items.map(item => (
        <div key={item.id}>
          <span>{item.picked + item.missing >= item.quantity ? '✓' : '○'}　{item.productName}{item.missing ? ` (${item.missing} unavailable)` : ''}</span>
          <b>{item.picked}/{item.quantity}</b>
        </div>
      )) : <p className="muted">Loading order checklist…</p>}
    </section>
  );
}
