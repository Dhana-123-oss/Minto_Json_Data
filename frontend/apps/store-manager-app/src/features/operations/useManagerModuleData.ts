import { useEffect, useState } from 'react';
import { api } from '../../services/api';
import type { Product, PurchaseOrder, Shift, Store } from '../../types';

export type ModuleRow = Record<string, unknown>;

type ModuleDataOptions = {
  module: string;
  storeId: string;
  reportFrom: string;
  reportTo: string;
};

export function useManagerModuleData({ module, storeId, reportFrom, reportTo }: ModuleDataOptions) {
  const [rows, setRows] = useState<ModuleRow[]>([]);
  const [riders, setRiders] = useState<ModuleRow[]>([]);
  const [staff, setStaff] = useState<ModuleRow[]>([]);
  const [directory, setDirectory] = useState<ModuleRow[]>([]);
  const [alerts, setAlerts] = useState<{ lowStock: ModuleRow[]; expiring: ModuleRow[] }>({ lowStock: [], expiring: [] });
  const [error, setError] = useState('');
  const [movements, setMovements] = useState<ModuleRow[]>([]);
  const [reportMetrics, setReportMetrics] = useState({ totalOrders: 0, deliveredOrders: 0, sales: 0, cancelledOrders: 0 });
  const [batchEdits, setBatchEdits] = useState<Record<string, { quantity: string; expiryDate: string }>>({});
  const [price, setPrice] = useState<Record<string, string>>({});
  const [capacity, setCapacity] = useState(20);

  async function load() {
    try {
      const query = storeId ? `?storeId=${encodeURIComponent(storeId)}` : '';
      const modulesWithPrimaryData = ['handovers', 'partners', 'staff', 'reports', 'cancellations', 'sla', 'alerts'];

      if (modulesWithPrimaryData.includes(module)) {
        const endpoints: Record<string, string> = {
          handovers: '/manager/handovers',
          partners: '/manager/riders',
          staff: '/manager/staff',
          reports: '/manager/reports',
          cancellations: '/manager/cancellations',
          sla: '/manager/sla',
          alerts: '/manager/alerts',
        };
        const reportQuery = new URLSearchParams();
        if (storeId) reportQuery.set('storeId', storeId);
        if (reportFrom) reportQuery.set('from', new Date(reportFrom).toISOString());
        if (reportTo) reportQuery.set('to', new Date(`${reportTo}T23:59:59`).toISOString());
        const suffix = module === 'reports' ? `?${reportQuery.toString()}` : query;
        const result = await api<any>(endpoints[module] + suffix);

        if (module === 'partners') {
          setRiders(result);
          setRows(await api<ModuleRow[]>(`/manager/orders${query}`));
        } else if (module === 'staff') {
          setStaff(result);
          setDirectory(await api<ModuleRow[]>(`/manager/staff/directory${query}`));
        } else if (module === 'alerts') {
          setAlerts(result);
        } else if (module === 'reports') {
          setReportMetrics(result);
          setRows(result.orders.map((order: ModuleRow) => ({ ...order, date: order.date, sales: `₹${order.sales}` })));
        } else {
          setRows(result);
        }
      }

      if (module === 'damaged') {
        setMovements(await api<ModuleRow[]>(`/manager/inventory/movements${query}`));
      }
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load this module.');
    }
  }

  async function loadExtra() {
    try {
      const query = storeId ? `?storeId=${encodeURIComponent(storeId)}` : '';

      if (module === 'orders') {
        setRows(await api<ModuleRow[]>(`/manager/orders${query}`));
        setStaff(await api<ModuleRow[]>(`/manager/staff${query}`));
      }
      if (module === 'packing') setRows(await api<ModuleRow[]>(`/manager/packing${query}`));
      if (module === 'batches') {
        const batches = await api<ModuleRow[]>(`/manager/batches${query}`);
        setRows(batches);
        setBatchEdits(Object.fromEntries(batches.map(batch => [String(batch.id), {
          quantity: String(batch.quantity),
          expiryDate: String(batch.expiryDate || ''),
        }])));
      }
      if (module === 'pricing') {
        const overrides = await api<ModuleRow[]>(`/manager/prices${query}`);
        setRows(overrides);
        setPrice(Object.fromEntries(overrides.map(item => [String(item.productId), String(item.price)])));
      }
      if (module === 'capacity') {
        const result = await api<any>(`/manager/capacity${query}`);
        setRows([result]);
        setCapacity(result.capacity);
      }
      if (module === 'audit') {
        const result = await api<any>(`/manager/audit${query}`);
        const records = [
          ...(result.audit || []).map((item: ModuleRow) => ({ ...item, recordType: 'Audit' })),
          ...(result.orderEvents || []).map((item: ModuleRow) => ({ ...item, recordType: 'Order', createdAt: item.occurredAt })),
        ];
        setRows(records.sort((first: ModuleRow, second: ModuleRow) =>
          new Date(String(second.createdAt || second.occurredAt)).getTime()
          - new Date(String(first.createdAt || first.occurredAt)).getTime()));
      }
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load this module.');
    }
  }

  useEffect(() => {
    setRows([]);
    void load();
    void loadExtra();
    if (module !== 'orders') return;

    const timer = window.setInterval(() => {
      const query = storeId ? `?storeId=${encodeURIComponent(storeId)}` : '';
      void api<ModuleRow[]>(`/manager/orders${query}`).then(setRows).catch(() => {});
    }, 10_000);
    return () => window.clearInterval(timer);
  }, [module, storeId]);

  return {
    rows, setRows, riders, setRiders, staff, setStaff, directory,
    alerts, error, setError, movements, reportMetrics, setReportMetrics,
    batchEdits, setBatchEdits, price, setPrice, capacity, setCapacity,
    load, loadExtra,
  };
}
