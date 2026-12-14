import { useState } from 'react';
import type { Product, PurchaseOrder, Shift, Store } from '../../types';
import { FormPromptDialog } from '../../components/common/FormPromptDialog';
import { useFormPrompt } from '../../hooks/useFormPrompt';
import { ManagerPanelProvider } from './ManagerPanelContext';
import { ManagerPanels } from './panels/ManagerPanels';
import { useManagerModuleActions } from './useManagerModuleActions';
import { useManagerModuleData } from './useManagerModuleData';

type ManagerModulePageProps = {
  module: string;
  storeId: string;
  stores: Store[];
  products: Product[];
  purchaseOrders: PurchaseOrder[];
  shifts: Shift[];
  onRefresh: () => void;
};

const headings: Record<string, string> = {
  orders: 'Live order management board',
  packing: 'Packing supervision',
  batches: 'Batch & expiry management',
  pricing: 'Authorized store-level pricing',
  capacity: 'Store capacity management',
  audit: 'Store audit history',
  handovers: 'Package handover monitoring',
  partners: 'Delivery partner coordination',
  receiving: 'Stock receiving',
  alerts: 'Low stock & expiry alerts',
  availability: 'Product availability',
  staff: 'Staff management',
  shifts: 'Shift management',
  reports: 'Sales & revenue reports',
  cancellations: 'Cancellation reports',
  sla: 'SLA monitoring',
  damaged: 'Damaged product management',
};

export function ManagerModulePage({
  module,
  storeId,
  stores,
  products,
  purchaseOrders,
  shifts,
  onRefresh,
}: ManagerModulePageProps) {
  const prompt = useFormPrompt();
  const [reportFrom, setReportFrom] = useState('');
  const [reportTo, setReportTo] = useState('');
  const data = useManagerModuleData({ module, storeId, reportFrom, reportTo });
  const actions = useManagerModuleActions({
    data,
    storeId,
    stores,
    products,
    purchaseOrders,
    shifts,
    onRefresh,
    ask: prompt.ask,
  });
  const panelContext = {
    module,
    storeId,
    stores,
    products,
    purchaseOrders,
    shifts,
    reportFrom,
    setReportFrom,
    reportTo,
    setReportTo,
    data,
    actions,
    prompt,
  };

  return (
    <ManagerPanelProvider value={panelContext}>
      <section className="content-panel">
        <div className="section-heading">
          <div>
            <small>STORE OPERATIONS</small>
            <h2>{headings[module] || 'Store operations'}</h2>
            <p>Data and actions for {storeId || 'the selected store'}.</p>
          </div>
          <button
            className="outline-button"
            onClick={() => { void data.load(); void data.loadExtra(); }}
            disabled={actions.busy}
          >
            Refresh
          </button>
        </div>

        {data.error && <p className="error-message">{data.error}</p>}
        {actions.note && <p className="notice">✓ {actions.note}</p>}
        <ManagerPanels />

        {prompt.request && (
          <FormPromptDialog
            request={prompt.request}
            onClose={() => prompt.finish(null)}
            onSubmit={value => prompt.finish(value)}
            onChange={prompt.update}
          />
        )}
      </section>
    </ManagerPanelProvider>
  );
}
